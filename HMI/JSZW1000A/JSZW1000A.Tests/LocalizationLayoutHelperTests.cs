namespace JSZW1000A.Tests;

[TestClass]
public class LocalizationLayoutHelperTests
{
    [TestMethod]
    public void FitControlText_ShortTextKeepsOriginalFont()
    {
        using Label label = CreateFixedLabel(new Size(240, 40), "Short", 14F);

        LocalizationLayoutHelper.FitControlText(label);

        Assert.AreEqual(14F, label.Font.Size, 0.01F);
    }

    [TestMethod]
    public void FitControlText_LongTextShrinksWithinMinimumFontSize()
    {
        using Label label = CreateFixedLabel(new Size(90, 30), "Retournement automatique", 14F);

        LocalizationLayoutHelper.FitControlText(label);

        Assert.IsTrue(label.Font.Size < 14F);
        Assert.IsTrue(label.Font.Size >= 8F);
    }

    [TestMethod]
    public void FitControlText_RepeatedCallsDoNotShrinkCumulatively()
    {
        using Label label = CreateFixedLabel(new Size(90, 30), "Retournement automatique", 14F);
        LocalizationLayoutHelper.FitControlText(label);
        float firstFittedSize = label.Font.Size;

        LocalizationLayoutHelper.FitControlText(label);

        Assert.AreEqual(firstFittedSize, label.Font.Size, 0.01F);
    }

    [TestMethod]
    public void FitControlText_AutoSizeLabelIsNotModified()
    {
        using Label label = CreateFixedLabel(new Size(40, 20), "Retournement automatique", 14F);
        label.AutoSize = true;

        LocalizationLayoutHelper.FitControlText(label);

        Assert.AreEqual(14F, label.Font.Size, 0.01F);
    }

    [TestMethod]
    public void Apply_TextChangedRefitsFromOriginalFont()
    {
        using Label label = CreateFixedLabel(new Size(90, 30), "Short", 14F);
        LocalizationLayoutHelper.Apply(label);

        label.Text = "Retournement automatique";
        float fittedSize = label.Font.Size;
        label.Text = "Short";

        Assert.IsTrue(fittedSize < 14F);
        Assert.AreEqual(14F, label.Font.Size, 0.01F);
    }

    private static Label CreateFixedLabel(Size size, string text, float fontSize)
    {
        return new Label
        {
            AutoSize = false,
            Size = size,
            Text = text,
            Font = new Font("Microsoft Sans Serif", fontSize)
        };
    }
}
