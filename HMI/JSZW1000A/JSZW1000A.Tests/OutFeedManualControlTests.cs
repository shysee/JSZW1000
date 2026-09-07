using System.Drawing;
using System.Reflection;
using JSZW1000A.SubWindows;

namespace JSZW1000A.Tests;

[TestClass]
public class OutFeedManualControlTests
{
    [TestInitialize]
    public void ResetArrays()
    {
        Array.Clear(MainFrm.Hmi_bArray);
        Array.Clear(MainFrm.Hmi_iArray);
        Array.Clear(MainFrm.Hmi_rArray);
        MainFrm.AdsConn = false;
        LocalizationManager.UseSessionLanguage(AppLanguage.ZhCn);
    }

    [TestMethod]
    public void MainForm_OutFeedButtonLivesInRightOperationRail()
    {
        using MainFrm main = new();
        Control[] matches = main.Controls.Find("btnOutFeed", true);

        Assert.AreEqual(1, matches.Length);
        Control button = matches[0];
        Assert.AreEqual("panel7", button.Parent?.Name);
        Assert.AreEqual(new Point(134, 718), button.Location);
        Assert.AreEqual(new Size(113, 54), button.Size);
    }

    [TestMethod]
    public void MomentaryExtendCommand_SetsAndReleasesMappedBit()
    {
        using OutFeedManualControl control = new();
        MainFrm.AdsConn = true;
        MainFrm.Hmi_iArray[20] = 3;
        MainFrm.Hmi_bArray[250] = true;
        MainFrm.Hmi_bArray[260] = true;
        control.RefreshFromPlc();

        Button extend = GetPrivateField<Button>(control, "btnOutFeedExtend");
        MethodInfo mouseDown = GetPrivateMethod(control, "OutFeedMomentary_MouseDown");
        MethodInfo mouseUp = GetPrivateMethod(control, "OutFeedMomentary_MouseUp");

        Assert.IsTrue(extend.Enabled);
        mouseDown.Invoke(control, new object[] { extend, new MouseEventArgs(MouseButtons.Left, 1, 1, 1, 0) });
        Assert.IsTrue(MainFrm.Hmi_bArray[231]);

        mouseUp.Invoke(control, new object[] { extend, new MouseEventArgs(MouseButtons.Left, 1, 1, 1, 0) });
        Assert.IsFalse(MainFrm.Hmi_bArray[231]);
    }

    [TestMethod]
    public void OutFeedResources_LoadForAllSupportedLanguages()
    {
        foreach (AppLanguage language in new[] { AppLanguage.ZhCn, AppLanguage.EnUs, AppLanguage.FrFr, AppLanguage.RuRu })
        {
            LocalizationManager.UseSessionLanguage(language);
            string title = Strings.Get("OutFeed.Title");
            string fault = Strings.Get("OutFeed.Status.Fault");
            string modeRequired = Strings.Get("OutFeed.Manual.ModeRequired");
            string cylinderTitle = Strings.Get("OutFeed.Manual.CylinderTitle");
            string rollerTitle = Strings.Get("OutFeed.Mechanism.Roller");

            Assert.IsFalse(string.IsNullOrWhiteSpace(title));
            Assert.AreNotEqual("OutFeed.Title", title);
            StringAssert.Contains(fault, "{0}");
            Assert.AreNotEqual("OutFeed.Manual.ModeRequired", modeRequired);
            Assert.AreNotEqual("OutFeed.Manual.CylinderTitle", cylinderTitle);
            Assert.AreNotEqual("OutFeed.Mechanism.Roller", rollerTitle);
        }
    }

    [TestMethod]
    public void ManualFeedback_ReflectsLiftRollerAndCylinderStates()
    {
        using OutFeedManualControl control = new();
        MainFrm.AdsConn = true;
        MainFrm.Hmi_iArray[20] = 3;
        MainFrm.Hmi_bArray[250] = true;
        MainFrm.Hmi_bArray[256] = true;
        MainFrm.Hmi_bArray[258] = true;
        MainFrm.Hmi_bArray[259] = true;
        MainFrm.Hmi_bArray[261] = true;
        MainFrm.Hmi_rArray[240] = 485F;
        MainFrm.Hmi_rArray[241] = 600F;
        MainFrm.Hmi_rArray[242] = 350F;

        control.RefreshFromPlc();

        Assert.AreEqual(Strings.Get("OutFeed.State.WorkHeight"), GetPrivateField<Label>(control, "lblLiftState").Text);
        Assert.AreEqual(Strings.Get("OutFeed.State.Running"), GetPrivateField<Label>(control, "lblRollerState").Text);
        StringAssert.Contains(GetPrivateField<Label>(control, "lblCylinderState").Text, Strings.Get("OutFeed.State.Extended"));
        StringAssert.Contains(GetPrivateField<Label>(control, "lblCylinderState").Text, Strings.Get("OutFeed.State.Slope"));
        Assert.IsTrue(GetPrivateField<Button>(control, "btnOutFeedRollerFwd").Enabled);
    }

    [TestMethod]
    public void AutoViewOutFeedStatus_ReportsBusyAndFaultReasons()
    {
        MainFrm.AdsConn = true;
        MainFrm.Hmi_bArray[250] = true;
        MainFrm.Hmi_bArray[253] = true;
        MainFrm.Hmi_iArray[241] = 30;
        string busy = SubOPAutoView.BuildOutFeedAutoStatus();
        StringAssert.Contains(busy, "30");
        StringAssert.Contains(busy, Strings.Get("OutFeed.Status.Busy").Split('｜')[0]);

        MainFrm.Hmi_bArray[253] = false;
        MainFrm.Hmi_bArray[255] = true;
        MainFrm.Hmi_iArray[242] = 8;
        string fault = SubOPAutoView.BuildOutFeedAutoStatus();
        StringAssert.Contains(fault, "OF8");
    }

    [TestMethod]
    public void PlcDisconnect_ClearsMomentaryCommandsAndDisablesActions()
    {
        using OutFeedManualControl control = new();
        MainFrm.Hmi_iArray[20] = 3;
        MainFrm.Hmi_bArray[250] = true;
        MainFrm.Hmi_bArray[260] = true;
        MainFrm.Hmi_bArray[231] = true;
        MainFrm.Hmi_bArray[255] = true;
        MainFrm.Hmi_bArray[262] = true;
        MainFrm.AdsConn = false;

        control.RefreshFromPlc();

        Assert.IsFalse(MainFrm.Hmi_bArray[231]);
        Button extend = GetPrivateField<Button>(control, "btnOutFeedExtend");
        Button acknowledge = GetPrivateField<Button>(control, "btnOutFeedAck");
        Button clearConfirm = GetPrivateField<Button>(control, "btnOutFeedClearConfirm");
        Assert.IsFalse(extend.Enabled);
        Assert.IsFalse(acknowledge.Enabled);
        Assert.IsFalse(clearConfirm.Enabled);
    }

    [TestMethod]
    public void IoDiagnostics_ContainsAllOutFeedPoints()
    {
        string[] expected =
        {
            "In_OutFeedLift_UpLimit",
            "In_OutFeedLift_DownLimit",
            "In_OutFeedPush_Work",
            "In_OutFeedPush_Base",
            "Out_OutFeedSlopeLift",
            "Out_OutFeedPush_Work",
            "Out_OutFeedPush_Base"
        };

        HashSet<string> symbols = new(GetIoSymbols("DigitalInputModules"));
        symbols.UnionWith(GetIoSymbols("DigitalOutputModules"));
        foreach (string symbol in expected)
            Assert.IsTrue(symbols.Contains(symbol), $"IO diagnostics missing {symbol}");
    }

    [TestMethod]
    public void OutFeedDialog_IsDesignerBackedFloatingForm()
    {
        using FrmOutFeed dialog = new();

        Assert.IsInstanceOfType<Form>(dialog);
        Assert.AreEqual(FormBorderStyle.None, dialog.FormBorderStyle);
        Assert.AreEqual(new Size(960, 576), dialog.ClientSize);
        Control[] content = dialog.Controls.Find("outFeedManualControl", true);
        Assert.AreEqual(1, content.Length);
        Assert.IsInstanceOfType<OutFeedManualControl>(content[0]);
        Assert.AreEqual(new Point(12, 12), content[0].Location);
        Assert.AreEqual(new Size(936, 552), content[0].Size);
        foreach (string groupName in new[]
        {
            "gbxLift", "gbxRoller", "gbxCylinder"
        })
        {
            Assert.AreEqual(1, content[0].Controls.Find(groupName, true).Length, groupName);
        }
        Assert.AreEqual(0, content[0].Controls.Find("pnlOutFeedSingle", true).Length);
    }

    [TestMethod]
    public void OutFeedDialog_RendersOnStaThread()
    {
        Exception? failure = null;
        int distinctColors = 0;
        Thread thread = new(() =>
        {
            try
            {
                ApplyRequestedLanguage();
                MainFrm.AdsConn = true;
                MainFrm.Hmi_iArray[20] = 3;
                MainFrm.Hmi_bArray[250] = true;
                MainFrm.Hmi_bArray[256] = true;
                MainFrm.Hmi_bArray[260] = true;
                using FrmOutFeed dialog = new();
                dialog.Show();
                Application.DoEvents();
                using Bitmap bitmap = new(dialog.Width, dialog.Height);
                dialog.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));

                HashSet<int> colors = new();
                for (int y = 0; y < bitmap.Height; y += 25)
                {
                    for (int x = 0; x < bitmap.Width; x += 25)
                        colors.Add(bitmap.GetPixel(x, y).ToArgb());
                }
                distinctColors = colors.Count;

                string? outputPath = Environment.GetEnvironmentVariable("OUTFEED_HMI_SCREENSHOT");
                if (!string.IsNullOrWhiteSpace(outputPath))
                    bitmap.Save(outputPath);

                dialog.Close();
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
            Assert.Fail(failure.ToString());

        Assert.IsTrue(distinctColors > 8);
    }

    [TestMethod]
    public void MainForm_OutFeedButtonOpensFloatingDialogWithoutReplacingPage()
    {
        Exception? failure = null;
        Thread thread = new(() =>
        {
            try
            {
                ApplyRequestedLanguage();
                using MainFrm main = new();
                MethodInfo showManual = GetPrivateMethod(main, "fun导航_手动");
                showManual.Invoke(main, null);
                Control host = main.Controls.Find("gpbSubWin", true).Single();
                Control originalPage = host.Controls.Cast<Control>().Single();
                bool dialogObserved = false;
                Size dialogSize = Size.Empty;
                Point dialogLocation = Point.Empty;
                EventHandler? closeDialogOnIdle = null;
                closeDialogOnIdle = (_, _) =>
                {
                    FrmOutFeed? dialog = Application.OpenForms.OfType<FrmOutFeed>().FirstOrDefault();
                    if (dialog == null)
                        return;

                    Application.Idle -= closeDialogOnIdle;
                    dialogObserved = true;
                    dialogSize = dialog.ClientSize;
                    dialogLocation = dialog.Location;
                    dialog.Close();
                };
                Application.Idle += closeDialogOnIdle;

                MethodInfo open = GetPrivateMethod(main, "btnOutFeed_Click");
                Button entry = (Button)main.Controls.Find("btnOutFeed", true).Single();
                try
                {
                    open.Invoke(main, new object[] { entry, EventArgs.Empty });
                }
                finally
                {
                    Application.Idle -= closeDialogOnIdle;
                }

                Assert.IsTrue(dialogObserved);
                Assert.AreEqual(new Size(960, 576), dialogSize);
                Assert.AreEqual(new Point(300, 180), dialogLocation);
                Assert.AreEqual(1, host.Controls.Count);
                Assert.AreSame(originalPage, host.Controls[0]);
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
            Assert.Fail(failure.ToString());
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

    private static IEnumerable<string> GetIoSymbols(string fieldName)
    {
        FieldInfo? field = typeof(SubOPIO).GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Static);
        Assert.IsNotNull(field);
        Assert.IsNotNull(field.GetValue(null));

        foreach (object module in (System.Collections.IEnumerable)field.GetValue(null)!)
        {
            PropertyInfo? pointsProperty = module.GetType().GetProperty("Points");
            Assert.IsNotNull(pointsProperty);
            foreach (object point in (System.Collections.IEnumerable)pointsProperty.GetValue(module)!)
            {
                PropertyInfo? symbolProperty = point.GetType().GetProperty("Symbol");
                Assert.IsNotNull(symbolProperty);
                yield return (string)symbolProperty.GetValue(point)!;
            }
        }
    }
}
