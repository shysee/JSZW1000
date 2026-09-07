using System.Drawing;
using System.Reflection;
using JSZW1000A.SubWindows;

namespace JSZW1000A.Tests;

[TestClass]
public class OutFeedSettingControlTests
{
    [TestInitialize]
    public void ResetArrays()
    {
        Array.Clear(MainFrm.Hmi_bArray);
        Array.Clear(MainFrm.Hmi_iArray);
        Array.Clear(MainFrm.Hmi_rArray);
        MainFrm.AdsConn = false;
        LocalizationManager.UseSessionLanguage(AppLanguage.ZhCn);
        SeedValidReadback();
    }

    [TestMethod]
    public void SettingPage_OutFeedSubviewHidesOriginalControlsAndFitsCanvas()
    {
        using MainFrm main = new();
        using SubOPSetting setting = new() { mf = main };
        setting.CreateControl();

        Button entry = (Button)setting.Controls.Find("btnOutFeedSettings", true).Single();
        Control overlay = setting.Controls.Find("outFeedSettingControl", true).Single();
        Control originalGroup = setting.Controls.Find("groupBox1", true).Single();
        entry.PerformClick();

        Assert.IsTrue(overlay.Visible);
        Assert.IsFalse(originalGroup.Visible);
        Assert.AreEqual(new Point(33, 32), overlay.Location);
        Assert.AreEqual(new Size(1450, 780), overlay.Size);
        Assert.IsTrue(overlay.Right <= 1516);
        Assert.IsTrue(overlay.Bottom <= 909);
    }

    [TestMethod]
    public void ValidParameterSet_StagesAllValuesAndReleasesApplyPulse()
    {
        Exception? failure = null;
        Thread thread = new(() =>
        {
            try
            {
                using OutFeedSettingControl control = new();
                control.Visible = true;
                MainFrm.AdsConn = true;
                control.LoadFromReadback();

                DataGridView grid = GetPrivateField<DataGridView>(control, "dgvParameters");
                Assert.AreEqual(20, grid.Rows.Count);

                Button enableSwitch = GetPrivateField<Button>(control, "btnEnableSwitch");
                Button apply = GetPrivateField<Button>(control, "btnApply");
                enableSwitch.PerformClick();
                apply.PerformClick();

                Assert.IsTrue(MainFrm.Hmi_bArray[270]);
                Assert.IsTrue(MainFrm.Hmi_bArray[271]);
                Assert.IsTrue(MainFrm.Hmi_bArray[272]);
                Assert.AreEqual(0F, MainFrm.Hmi_rArray[270], 0.001F);
                Assert.AreEqual(100F, MainFrm.Hmi_rArray[271], 0.001F);
                Assert.AreEqual(-10F, MainFrm.Hmi_rArray[272], 0.001F);
                Assert.AreEqual(5000, MainFrm.Hmi_iArray[270]);

                DateTime until = DateTime.UtcNow.AddMilliseconds(350);
                while (DateTime.UtcNow < until)
                {
                    Application.DoEvents();
                    Thread.Sleep(10);
                }
                Assert.IsFalse(MainFrm.Hmi_bArray[272]);
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure != null)
            throw failure;
    }

    [TestMethod]
    public void SettingResources_LoadForAllSupportedLanguages()
    {
        foreach (AppLanguage language in new[] { AppLanguage.ZhCn, AppLanguage.EnUs, AppLanguage.FrFr, AppLanguage.RuRu })
        {
            LocalizationManager.UseSessionLanguage(language);
            Assert.AreNotEqual("Setting.OutFeed.Title", Strings.Get("Setting.OutFeed.Title"));
            Assert.AreNotEqual("Setting.OutFeed.LiftLow", Strings.Get("Setting.OutFeed.LiftLow"));
            Assert.AreNotEqual("Setting.OutFeed.State.Offline", Strings.Get("Setting.OutFeed.State.Offline"));
            Assert.AreNotEqual("Setting.OutFeed.Status.Disconnected", Strings.Get("Setting.OutFeed.Status.Disconnected"));
            StringAssert.Contains(Strings.Get("Setting.OutFeed.Error.InvalidValue"), "{0}");
        }
    }

    [TestMethod]
    public void SettingHeaderLabels_FitForAllSupportedLanguages()
    {
        foreach (AppLanguage language in new[] { AppLanguage.ZhCn, AppLanguage.EnUs, AppLanguage.FrFr, AppLanguage.RuRu })
        {
            LocalizationManager.UseSessionLanguage(language);
            using OutFeedSettingControl control = new();
            foreach (string fieldName in new[] { "lblEnable", "lblValveValidated" })
            {
                Label label = GetPrivateField<Label>(control, fieldName);
                Size measured = TextRenderer.MeasureText(
                    label.Text,
                    label.Font,
                    Size.Empty,
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
                Assert.IsTrue(measured.Width <= label.ClientSize.Width, $"{language}/{fieldName}: {measured.Width}px > {label.ClientSize.Width}px");
            }
        }
    }

    [TestMethod]
    public void DisconnectedSettings_AreReadOnlyAndDoNotClaimSync()
    {
        using OutFeedSettingControl control = new();
        MainFrm.AdsConn = false;

        control.LoadFromReadback();

        DataGridView grid = GetPrivateField<DataGridView>(control, "dgvParameters");
        Label status = GetPrivateField<Label>(control, "lblStatus");
        Assert.IsTrue(grid.Columns[1].ReadOnly);
        Assert.AreEqual(Strings.Get("Setting.OutFeed.State.Offline"), grid.Rows[0].Cells[4].Value);
        Assert.AreEqual(Strings.Get("Setting.OutFeed.Status.Disconnected"), status.Text);
        StringAssert.Contains(
            GetPrivateField<Label>(control, "lblEnableReadback").Text,
            Strings.Get("Setting.OutFeed.State.Offline"));
        Assert.IsFalse(GetPrivateField<Button>(control, "btnEnableSwitch").Enabled);
        Assert.IsFalse(GetPrivateField<Button>(control, "btnValveSwitch").Enabled);
        Assert.IsFalse(GetPrivateField<Button>(control, "btnReload").Enabled);
        Assert.IsFalse(GetPrivateField<Button>(control, "btnApply").Enabled);
    }

    [TestMethod]
    public void ReconnectWithoutLocalEdits_ReloadsCurrentReadback()
    {
        using OutFeedSettingControl control = new();
        MainFrm.AdsConn = false;
        control.LoadFromReadback();
        MainFrm.Hmi_rArray[285] = 42F;
        MainFrm.AdsConn = true;

        GetPrivateMethod(control, "refreshTimer_Tick").Invoke(control, new object?[] { control, EventArgs.Empty });

        DataGridView grid = GetPrivateField<DataGridView>(control, "dgvParameters");
        Label status = GetPrivateField<Label>(control, "lblStatus");
        Assert.IsFalse(grid.Columns[1].ReadOnly);
        Assert.AreEqual(MainFrm.FormatDisplayLength(42F), grid.Rows[0].Cells[1].Value);
        Assert.AreEqual(Strings.Get("Setting.OutFeed.Status.Loaded"), status.Text);
        Assert.IsFalse(
            GetPrivateField<Label>(control, "lblEnableReadback").Text.Contains(
                Strings.Get("Setting.OutFeed.State.Offline"),
                StringComparison.Ordinal));
        Assert.IsTrue(GetPrivateField<Button>(control, "btnApply").Enabled);
    }

    [TestMethod]
    public void SettingControl_RendersOnStaThread()
    {
        Exception? failure = null;
        int distinctColors = 0;
        Thread thread = new(() =>
        {
            try
            {
                ApplyRequestedLanguage();
                using OutFeedSettingControl control = new();
                control.Visible = true;
                control.LoadFromReadback();
                control.CreateControl();
                using Bitmap bitmap = new(control.Width, control.Height);
                control.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));

                HashSet<int> colors = new();
                for (int y = 0; y < bitmap.Height; y += 30)
                {
                    for (int x = 0; x < bitmap.Width; x += 30)
                        colors.Add(bitmap.GetPixel(x, y).ToArgb());
                }
                distinctColors = colors.Count;

                string? outputPath = Environment.GetEnvironmentVariable("OUTFEED_SETTING_SCREENSHOT");
                if (!string.IsNullOrWhiteSpace(outputPath))
                    bitmap.Save(outputPath);
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure != null)
            throw failure;
        Assert.IsTrue(distinctColors > 8);
    }

    private static void SeedValidReadback()
    {
        MainFrm.Hmi_bArray[280] = false;
        MainFrm.Hmi_bArray[281] = true;
        float[] realValues = { 0, 100, -10, 110, 50, 100, 100, 10, 0.5F, 100, 20, 500, 5 };
        for (int i = 0; i < realValues.Length; i++)
            MainFrm.Hmi_rArray[285 + i] = realValues[i];

        short[] timeValues = { 5000, 5000, 10000, 10000, 1000, 1000, 100 };
        for (int i = 0; i < timeValues.Length; i++)
            MainFrm.Hmi_iArray[285 + i] = timeValues[i];
    }

    private static T GetPrivateField<T>(object instance, string name) where T : class
    {
        FieldInfo? field = instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(field);
        return (T)field.GetValue(instance)!;
    }

    private static MethodInfo GetPrivateMethod(object instance, string name)
    {
        MethodInfo? method = instance.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(method);
        return method;
    }

    private static void ApplyRequestedLanguage()
    {
        string? language = Environment.GetEnvironmentVariable("OUTFEED_TEST_LANGUAGE");
        LocalizationManager.UseSessionLanguage(language switch
        {
            "en-US" => AppLanguage.EnUs,
            "fr-FR" => AppLanguage.FrFr,
            "ru-RU" => AppLanguage.RuRu,
            _ => AppLanguage.ZhCn
        });
    }
}
