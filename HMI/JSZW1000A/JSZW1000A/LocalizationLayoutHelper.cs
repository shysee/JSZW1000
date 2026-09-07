using System.Runtime.CompilerServices;

namespace JSZW1000A
{
    internal static class LocalizationLayoutHelper
    {
        private const float MinimumLabelFontSize = 8F;
        private const float MinimumButtonFontSize = 8F;
        private const float MinimumGroupBoxFontSize = 9F;
        private const float FontStep = 0.5F;
        private static readonly ConditionalWeakTable<Control, ControlTextState> States = new();

        public static void Apply(Control root)
        {
            InstallRecursive(root);
        }

        internal static void FitControlText(Control control)
        {
            ControlTextState state = States.GetValue(control, CreateState);
            FitControlText(control, state);
        }

        private static void InstallRecursive(Control control)
        {
            ControlTextState state = States.GetValue(control, CreateState);
            if (!state.EventsInstalled)
            {
                control.TextChanged += Control_TextChanged;
                control.FontChanged += Control_FontChanged;
                control.SizeChanged += Control_SizeChanged;
                control.ControlAdded += Control_ControlAdded;
                control.Disposed += Control_Disposed;
                state.EventsInstalled = true;
            }

            FitControlText(control, state);

            foreach (Control child in control.Controls)
                InstallRecursive(child);
        }

        private static ControlTextState CreateState(Control control)
        {
            return new ControlTextState(control.Font);
        }

        private static void Control_TextChanged(object? sender, EventArgs e)
        {
            if (sender is Control control && States.TryGetValue(control, out ControlTextState? state))
                FitControlText(control, state);
        }

        private static void Control_FontChanged(object? sender, EventArgs e)
        {
            if (sender is not Control control || !States.TryGetValue(control, out ControlTextState? state) || state.IsApplying)
                return;

            state.FittedFont?.Dispose();
            state.FittedFont = null;
            state.BaseFont = control.Font;
            FitControlText(control, state);
        }

        private static void Control_SizeChanged(object? sender, EventArgs e)
        {
            if (sender is Control control && States.TryGetValue(control, out ControlTextState? state))
                FitControlText(control, state);
        }

        private static void Control_ControlAdded(object? sender, ControlEventArgs e)
        {
            if (e.Control != null)
                InstallRecursive(e.Control);
        }

        private static void Control_Disposed(object? sender, EventArgs e)
        {
            if (sender is Control control && States.TryGetValue(control, out ControlTextState? state))
            {
                state.FittedFont?.Dispose();
                state.FittedFont = null;
            }
        }

        private static void FitControlText(Control control, ControlTextState state)
        {
            if (state.IsApplying || !ShouldFit(control))
                return;

            Size availableSize = GetAvailableTextSize(control);
            if (availableSize.Width <= 0 || availableSize.Height <= 0)
                return;

            Font baseFont = state.BaseFont;
            if (TextFits(control, baseFont, availableSize))
            {
                ApplyFont(control, state, baseFont, null);
                return;
            }

            float minimumSize = Math.Min(baseFont.Size, GetMinimumFontSize(control));
            for (float size = baseFont.Size - FontStep; size >= minimumSize; size -= FontStep)
            {
                Font candidate = new(baseFont.FontFamily, size, baseFont.Style, baseFont.Unit, baseFont.GdiCharSet, baseFont.GdiVerticalFont);
                if (TextFits(control, candidate, availableSize))
                {
                    ApplyFont(control, state, candidate, candidate);
                    return;
                }

                candidate.Dispose();
            }

            Font minimumFont = new(baseFont.FontFamily, minimumSize, baseFont.Style, baseFont.Unit, baseFont.GdiCharSet, baseFont.GdiVerticalFont);
            ApplyFont(control, state, minimumFont, minimumFont);
        }

        private static bool ShouldFit(Control control)
        {
            if (control.IsDisposed || string.IsNullOrWhiteSpace(control.Text))
                return false;

            if (control.Tag is string tag && string.Equals(tag, "NoAutoTextFit", StringComparison.OrdinalIgnoreCase))
                return false;

            return control switch
            {
                Label label => !label.AutoSize,
                ButtonBase button => !button.AutoSize,
                GroupBox => true,
                _ => false
            };
        }

        private static float GetMinimumFontSize(Control control)
        {
            return control switch
            {
                GroupBox => MinimumGroupBoxFontSize,
                ButtonBase => MinimumButtonFontSize,
                _ => MinimumLabelFontSize
            };
        }

        private static Size GetAvailableTextSize(Control control)
        {
            int width = control.ClientSize.Width - control.Padding.Horizontal;
            int height = control.ClientSize.Height - control.Padding.Vertical;

            if (control is GroupBox)
            {
                width -= 20;
                height = Math.Min(height, control.Font.Height + 6);
            }
            else if (control is CheckBox or RadioButton)
            {
                width -= 22;
            }
            else if (control is Button button && button.Image != null)
            {
                if (button.TextImageRelation is TextImageRelation.ImageBeforeText or TextImageRelation.TextBeforeImage)
                    width -= button.Image.Width + 6;
                else if (button.TextImageRelation is TextImageRelation.ImageAboveText or TextImageRelation.TextAboveImage)
                    height -= button.Image.Height + 6;
            }

            return new Size(Math.Max(0, width - 4), Math.Max(0, height - 2));
        }

        private static bool TextFits(Control control, Font font, Size availableSize)
        {
            bool multiline = control.Text.Contains('\n') || availableSize.Height >= font.Height * 2;
            TextFormatFlags flags = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            Size measured;

            if (multiline && control is not GroupBox)
            {
                flags |= TextFormatFlags.WordBreak;
                measured = TextRenderer.MeasureText(control.Text, font, new Size(availableSize.Width, int.MaxValue), flags);
            }
            else
            {
                flags |= TextFormatFlags.SingleLine;
                measured = TextRenderer.MeasureText(control.Text, font, Size.Empty, flags);
            }

            return measured.Width <= availableSize.Width && measured.Height <= availableSize.Height;
        }

        private static void ApplyFont(Control control, ControlTextState state, Font font, Font? fittedFont)
        {
            Font? previousFittedFont = state.FittedFont;
            if (ReferenceEquals(control.Font, font))
            {
                if (!ReferenceEquals(previousFittedFont, fittedFont))
                    previousFittedFont?.Dispose();
                state.FittedFont = fittedFont;
                return;
            }

            state.IsApplying = true;
            try
            {
                control.Font = font;
                state.FittedFont = fittedFont;
            }
            finally
            {
                state.IsApplying = false;
            }

            if (!ReferenceEquals(previousFittedFont, fittedFont))
                previousFittedFont?.Dispose();
        }

        private sealed class ControlTextState
        {
            public ControlTextState(Font baseFont)
            {
                BaseFont = baseFont;
            }

            public Font BaseFont { get; set; }
            public Font? FittedFont { get; set; }
            public bool EventsInstalled { get; set; }
            public bool IsApplying { get; set; }
        }
    }
}
