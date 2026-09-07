using ClosedXML.Excel;
using System.ComponentModel;
using System.Globalization;

namespace JSZW1000A.SubWindows
{
    public partial class SubOPHydraulic : UserControl
    {
        private const string WorkbookName = "HydraulicParameters.xlsx";
        private readonly BindingList<HydraulicParameterRow> parameterRows = new();
        private readonly Dictionary<int, HydraulicParameterRow> parameterByIndex = new();
        private MainFrm mf = null!;

        public SubOPHydraulic()
        {
            InitializeComponent();
            ConfigureGrid();
            LoadDefaultRows();
        }

        public SubOPHydraulic(MainFrm owner) : this()
        {
            mf = owner;
        }

        private static string WorkbookPath => Path.Combine(Application.StartupPath, WorkbookName);

        private void SubOPHydraulic_Load(object sender, EventArgs e)
        {
            ApplyValuesFromPlcMemory(useDefaultWhenEmpty: true);
        }

        private void ConfigureGrid()
        {
            dgvParameters.AutoGenerateColumns = false;
            dgvParameters.Columns.Clear();
            dgvParameters.Columns.Add(MakeTextColumn(nameof(HydraulicParameterRow.AdvParaIndex), "AdvPara", 72, true));
            dgvParameters.Columns.Add(MakeTextColumn(nameof(HydraulicParameterRow.GroupName), "类型", 92, true));
            dgvParameters.Columns.Add(MakeTextColumn(nameof(HydraulicParameterRow.ActionName), "动作", 150, true));
            dgvParameters.Columns.Add(MakeTextColumn(nameof(HydraulicParameterRow.ParameterName), "参数", 180, true));
            dgvParameters.Columns.Add(MakeTextColumn(nameof(HydraulicParameterRow.Value), "数值", 96, false));
            dgvParameters.Columns.Add(MakeTextColumn(nameof(HydraulicParameterRow.Unit), "单位", 76, true));
            dgvParameters.Columns.Add(MakeTextColumn(nameof(HydraulicParameterRow.DefaultValue), "默认值", 96, true));
            dgvParameters.Columns.Add(MakeTextColumn(nameof(HydraulicParameterRow.RangeText), "范围", 126, true));
            dgvParameters.Columns.Add(MakeTextColumn(nameof(HydraulicParameterRow.Description), "说明", 310, true));

            dgvParameters.DataSource = parameterRows;
            dgvParameters.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(45, 56, 68);
            dgvParameters.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvParameters.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            dgvParameters.DefaultCellStyle.BackColor = Color.FromArgb(33, 40, 48);
            dgvParameters.DefaultCellStyle.ForeColor = Color.FromArgb(230, 230, 230);
            dgvParameters.DefaultCellStyle.SelectionBackColor = Color.FromArgb(59, 92, 125);
            dgvParameters.DefaultCellStyle.SelectionForeColor = Color.White;
            dgvParameters.DefaultCellStyle.Font = new Font("Microsoft YaHei UI", 10F);
            dgvParameters.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(39, 47, 56);
        }

        private static DataGridViewTextBoxColumn MakeTextColumn(string propertyName, string header, int width, bool readOnly)
        {
            return new DataGridViewTextBoxColumn
            {
                DataPropertyName = propertyName,
                HeaderText = header,
                Name = propertyName,
                Width = width,
                ReadOnly = readOnly,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
        }

        private void LoadDefaultRows()
        {
            parameterRows.Clear();
            parameterByIndex.Clear();

            AddRow(2, "速度", "上滑台前进", "快速流量", 540, "0-1000", 0, 1000, "现有 CNST_APRON_TOPSLIDE_FWD_SPD");
            AddRow(3, "速度", "上滑台前进", "慢速流量", 143, "0-1000", 0, 1000, "现有 CNST_APRON_TOPSLIDE_FWD_CREEP_SPD");
            AddRow(4, "速度", "上滑台返回", "快速流量", 428, "0-1000", 0, 1000, "现有 CNST_APRON_TOPSLIDE_BWD_SPD");
            AddRow(5, "速度", "上滑台返回", "慢速流量", 143, "0-1000", 0, 1000, "现有 CNST_APRON_TOPSLIDE_BWD_CREEP_SPD");
            AddRow(6, "速度", "下滑台前进", "快速流量", 540, "0-1000", 0, 1000, "现有 CNST_APRON_BTMSLIDE_FWD_SPD");
            AddRow(7, "速度", "下滑台前进", "慢速流量", 143, "0-1000", 0, 1000, "现有 CNST_APRON_BTMSLIDE_FWD_CREEP_SPD");
            AddRow(8, "速度", "下滑台返回", "快速流量", 428, "0-1000", 0, 1000, "现有 CNST_APRON_BTMSLIDE_BWD_SPD");
            AddRow(9, "速度", "下滑台返回", "慢速流量", 143, "0-1000", 0, 1000, "现有 CNST_APRON_BTMSLIDE_BWD_CREEP_SPD");

            AddRow(24, "速度", "上折弯前进", "快速流量", 714, "0-1000", 0, 1000, "现有 CNST_APRON_TOPFOLD_FWD_SPD");
            AddRow(25, "速度", "上折弯前进", "慢速流量", 143, "0-1000", 0, 1000, "现有 CNST_APRON_TOPFOLD_FWD_CREEP_SPD");
            AddRow(26, "速度", "上折弯返回", "快速流量", 428, "0-1000", 0, 1000, "现有 CNST_APRON_TOPFOLD_BWD_SPD");
            AddRow(27, "速度", "上折弯返回", "慢速流量", 143, "0-1000", 0, 1000, "现有 CNST_APRON_TOPFOLD_BWD_CREEP_SPD");
            AddRow(28, "速度", "下折弯前进", "快速流量", 714, "0-1000", 0, 1000, "现有 CNST_APRON_BTMFOLD_FWD_SPD");
            AddRow(29, "速度", "下折弯前进", "慢速流量", 143, "0-1000", 0, 1000, "现有 CNST_APRON_BTMFOLD_FWD_CREEP_SPD");
            AddRow(30, "速度", "下折弯返回", "快速流量", 428, "0-1000", 0, 1000, "现有 CNST_APRON_BTMFOLD_BWD_SPD");
            AddRow(31, "速度", "下折弯返回", "慢速流量", 143, "0-1000", 0, 1000, "现有 CNST_APRON_BTMFOLD_BWD_CREEP_SPD");

            AddRow(80, "压力", "空载", "待机压力", 5, "0-1000", 0, 1000, "无液压动作时压力给定");
            AddRow(81, "压力", "上滑台", "快速压力", 450, "0-1000", 0, 1000, "上滑台非慢速段压力");
            AddRow(82, "压力", "上滑台", "慢速压力", 320, "0-1000", 0, 1000, "上滑台慢速段压力");
            AddRow(96, "压力", "上滑台", "回程压力", 380, "0-1000", 0, 1000, "上滑台回程段压力，独立于快进/慢速");
            AddRow(83, "压力", "下滑台", "快速压力", 600, "0-1000", 0, 1000, "下滑台非慢速段压力");
            AddRow(84, "压力", "下滑台", "慢速压力", 450, "0-1000", 0, 1000, "下滑台慢速段压力");
            AddRow(97, "压力", "下滑台", "回程压力", 520, "0-1000", 0, 1000, "下滑台回程段压力，抗自滑");
            AddRow(98, "压力", "上折弯", "接近压力", 700, "0-1000", 0, 1000, "上折弯接近段压力，距目标角 > 接近阈值");
            AddRow(85, "压力", "上折弯", "成型压力", 820, "0-1000", 0, 1000, "上折弯主成形段压力");
            AddRow(86, "压力", "上折弯", "慢速压力", 780, "0-1000", 0, 1000, "上折弯减速区压力");
            AddRow(87, "压力", "上折弯", "保压压力", 700, "0-1000", 0, 1000, "上折弯到位保压压力");
            AddRow(99, "压力", "上折弯", "回程压力", 480, "0-1000", 0, 1000, "上折弯回程段压力，独立于成形段");
            AddRow(100, "压力", "下折弯", "接近压力", 820, "0-1000", 0, 1000, "下折弯接近段压力");
            AddRow(88, "压力", "下折弯", "成型压力", 920, "0-1000", 0, 1000, "下折弯主成形段压力");
            AddRow(89, "压力", "下折弯", "慢速压力", 880, "0-1000", 0, 1000, "下折弯减速区压力");
            AddRow(90, "压力", "下折弯", "保压压力", 800, "0-1000", 0, 1000, "下折弯到位保压压力");
            AddRow(101, "压力", "下折弯", "回程压力", 560, "0-1000", 0, 1000, "下折弯回程段压力");
            AddRow(102, "压力", "折弯分段", "接近阈值", 30, "0-90", 0, 90, "折弯 Approach/Forming 分段角度阈值，距目标角大于此值为接近段");
            AddRow(91, "压力", "压力斜坡", "上升步长", 25, "0-500", 0, 500, "每周期压力上升步长");
            AddRow(92, "压力", "压力斜坡", "下降步长", 40, "0-500", 0, 500, "每周期压力下降步长");
            AddRow(93, "阀", "折弯阀", "预关距离", 0.5f, "0-20", 0, 20, "距离目标角度小于该值时预关阀");
            AddRow(94, "速度", "泵斜坡", "流量上升步长", 100, "0-500", 0, 500, "每周期泵流量上升步长");
            AddRow(95, "速度", "泵斜坡", "流量下降步长", 200, "0-500", 0, 500, "每周期泵流量下降步长");
        }

        private void AddRow(int advParaIndex, string groupName, string actionName, string parameterName, float defaultValue, string unit, float minValue, float maxValue, string description)
        {
            var row = new HydraulicParameterRow
            {
                AdvParaIndex = advParaIndex,
                GroupName = groupName,
                ActionName = actionName,
                ParameterName = parameterName,
                Value = defaultValue,
                DefaultValue = defaultValue,
                Unit = unit,
                MinValue = minValue,
                MaxValue = maxValue,
                Description = description
            };
            parameterRows.Add(row);
            parameterByIndex[advParaIndex] = row;
        }

        private void ApplyValuesFromPlcMemory(bool useDefaultWhenEmpty)
        {
            foreach (HydraulicParameterRow row in parameterRows)
            {
                float plcValue = MainFrm.Hmi_rAdvPara[row.AdvParaIndex];
                row.Value = useDefaultWhenEmpty && Math.Abs(plcValue) < 0.0001f
                    ? row.DefaultValue
                    : plcValue;
            }
            dgvParameters.Refresh();
        }

        private bool TryCommitGridEdits()
        {
            dgvParameters.EndEdit();
            foreach (HydraulicParameterRow row in parameterRows)
            {
                if (!row.IsValueInRange())
                {
                    MessageBox.Show($"{row.ActionName} {row.ParameterName} 超出范围：{row.RangeText}");
                    return false;
                }
            }
            return true;
        }

        private void btnReadPlc_Click(object sender, EventArgs e)
        {
            ApplyValuesFromPlcMemory(useDefaultWhenEmpty: false);
        }

        private void btnDownloadPlc_Click(object sender, EventArgs e)
        {
            if (!TryCommitGridEdits())
                return;

            foreach (HydraulicParameterRow row in parameterRows)
            {
                MainFrm.Hmi_rAdvPara[row.AdvParaIndex] = row.Value;
                mf.AdsWritePlc1AdvPara(row.AdvParaIndex, row.Value);
            }
            MessageBox.Show("液压参数已下载到PLC。");
        }

        private void btnSaveExcel_Click(object sender, EventArgs e)
        {
            if (!TryCommitGridEdits())
                return;

            using var workbook = new XLWorkbook();
            IXLWorksheet sheet = workbook.Worksheets.Add("Hydraulic");
            sheet.Cell(1, 1).Value = "AdvParaIndex";
            sheet.Cell(1, 2).Value = "Group";
            sheet.Cell(1, 3).Value = "Action";
            sheet.Cell(1, 4).Value = "Parameter";
            sheet.Cell(1, 5).Value = "Value";
            sheet.Cell(1, 6).Value = "Unit";
            sheet.Cell(1, 7).Value = "Default";
            sheet.Cell(1, 8).Value = "Range";
            sheet.Cell(1, 9).Value = "Description";

            for (int i = 0; i < parameterRows.Count; i++)
            {
                HydraulicParameterRow row = parameterRows[i];
                int excelRow = i + 2;
                sheet.Cell(excelRow, 1).Value = row.AdvParaIndex;
                sheet.Cell(excelRow, 2).Value = row.GroupName;
                sheet.Cell(excelRow, 3).Value = row.ActionName;
                sheet.Cell(excelRow, 4).Value = row.ParameterName;
                sheet.Cell(excelRow, 5).Value = row.Value;
                sheet.Cell(excelRow, 6).Value = row.Unit;
                sheet.Cell(excelRow, 7).Value = row.DefaultValue;
                sheet.Cell(excelRow, 8).Value = row.RangeText;
                sheet.Cell(excelRow, 9).Value = row.Description;
            }

            IXLRange? usedRange = sheet.RangeUsed();
            usedRange?.SetAutoFilter();
            sheet.Columns().AdjustToContents();
            workbook.SaveAs(WorkbookPath);
            MessageBox.Show($"液压参数已保存：{WorkbookPath}");
        }

        private void btnLoadExcel_Click(object sender, EventArgs e)
        {
            if (!File.Exists(WorkbookPath))
            {
                MessageBox.Show($"未找到文件：{WorkbookPath}");
                return;
            }

            using var workbook = new XLWorkbook(WorkbookPath);
            IXLWorksheet sheet = workbook.Worksheet(1);
            int lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;
            for (int rowIndex = 2; rowIndex <= lastRow; rowIndex++)
            {
                if (!sheet.Cell(rowIndex, 1).TryGetValue(out int advParaIndex))
                    continue;
                if (!parameterByIndex.TryGetValue(advParaIndex, out HydraulicParameterRow? row))
                    continue;
                row.Value = ReadFloatCell(sheet.Cell(rowIndex, 5), row.Value);
            }

            dgvParameters.Refresh();
            MessageBox.Show("液压参数已从Excel导入，点击“下载到PLC”后生效。");
        }

        private static float ReadFloatCell(IXLCell cell, float fallback)
        {
            if (cell.TryGetValue(out double numericValue))
                return Convert.ToSingle(numericValue);

            string text = cell.GetFormattedString();
            if (float.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out float value)
                || float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                return value;

            return fallback;
        }

        private void btnRestoreDefault_Click(object sender, EventArgs e)
        {
            foreach (HydraulicParameterRow row in parameterRows)
                row.Value = row.DefaultValue;
            dgvParameters.Refresh();
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            mf.ShowSettingPage();
        }

        private void dgvParameters_CellValidating(object sender, DataGridViewCellValidatingEventArgs e)
        {
            if (dgvParameters.Columns[e.ColumnIndex].DataPropertyName != nameof(HydraulicParameterRow.Value))
                return;

            if (!TryParseGridFloat(Convert.ToString(e.FormattedValue, CultureInfo.CurrentCulture), out float value))
            {
                e.Cancel = true;
                MessageBox.Show("请输入数字。");
                return;
            }

            HydraulicParameterRow row = parameterRows[e.RowIndex];
            if (value < row.MinValue || value > row.MaxValue)
            {
                e.Cancel = true;
                MessageBox.Show($"{row.ActionName} {row.ParameterName} 超出范围：{row.RangeText}");
            }
        }

        private void dgvParameters_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || dgvParameters.Columns[e.ColumnIndex].DataPropertyName != nameof(HydraulicParameterRow.Value))
                return;

            object? rawValue = dgvParameters.Rows[e.RowIndex].Cells[e.ColumnIndex].Value;
            if (TryParseGridFloat(Convert.ToString(rawValue, CultureInfo.CurrentCulture), out float value))
                parameterRows[e.RowIndex].Value = value;
            dgvParameters.Refresh();
        }

        private static bool TryParseGridFloat(string? text, out float value)
        {
            return float.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value)
                || float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private void dgvParameters_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            e.ThrowException = false;
            MessageBox.Show("参数格式错误，请输入数字。");
        }

        private sealed class HydraulicParameterRow
        {
            public int AdvParaIndex { get; set; }
            public string GroupName { get; set; } = string.Empty;
            public string ActionName { get; set; } = string.Empty;
            public string ParameterName { get; set; } = string.Empty;
            public float Value { get; set; }
            public string Unit { get; set; } = string.Empty;
            public float DefaultValue { get; set; }
            public float MinValue { get; set; }
            public float MaxValue { get; set; }
            public string Description { get; set; } = string.Empty;
            public string RangeText => $"{MinValue:G}-{MaxValue:G}";

            public bool IsValueInRange()
            {
                return !float.IsNaN(Value)
                    && !float.IsInfinity(Value)
                    && Value >= MinValue
                    && Value <= MaxValue;
            }
        }
    }
}
