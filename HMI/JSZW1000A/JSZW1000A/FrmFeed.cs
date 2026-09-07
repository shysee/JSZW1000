using Newtonsoft.Json;
using System.Data;

namespace JSZW1000A
{
    public partial class FrmFeed : Form
    {
        MainFrm mf;

        public FrmFeed(MainFrm mf1)
        {
            InitializeComponent();
            this.mf = mf1;
            setLang();
            GroupsNeeded.ReadOnly = false;
        }

        private void setLang()
        {
            LocalizationManager.ApplyResources(this);

            if (MainFrm.Lang == 0)
            {
                btn列表插入.Font = btn列表_清除.Font = new System.Drawing.Font("宋体", 10F);
                btn料架后退.Font = btn料架前进.Font = btn移动装料架.Font = btn确认.Font = button1.Font = new System.Drawing.Font("宋体", 11.25F);
                label117.Font = label119.Font = label5.Font = label7.Font = new System.Drawing.Font("微软雅黑", 12F);
                label9.Font = label6.Font = new System.Drawing.Font("宋体", 11.25F);
            }
            else
            {
                btn列表插入.Font = btn列表_清除.Font = btn料架后退.Font = btn料架前进.Font = btn移动装料架.Font = btn确认.Font = button1.Font = new System.Drawing.Font("Calibri", 11F);
                label117.Font = label119.Font = label5.Font = label7.Font = label9.Font = label6.Font = new System.Drawing.Font("Calibri", 11F);
            }

            string unit = MainFrm.GetLengthUnitLabel();
            Index.HeaderText = Strings.Get("Feed.Column.Index");
            Length.HeaderText = Strings.Format("Feed.Column.Length", unit);
            WidthColumn.HeaderText = Strings.Format("Feed.Column.Width", unit);
            Thickness.HeaderText = Strings.Format("Feed.Column.Thickness", unit);
            Quantity.HeaderText = Strings.Get("Feed.Column.Quantity");
            GroupsNeeded.HeaderText = Strings.Get("Feed.Column.Groups");
            Batch.HeaderText = Strings.Get("Feed.Column.Batch");
            Total.HeaderText = Strings.Get("Feed.Column.Total");

            btn列表插入.Text = Strings.Get("Feed.Action.Insert");
            btn列表_清除.Text = Strings.Get("Feed.Action.Delete");
            btn确认.Text = Strings.Get("Feed.Action.Confirm");
            button1.Text = Strings.Get("Feed.Action.Back");
            btn料架前进.Text = Strings.Get("Feed.Action.RackForward");
            btn料架后退.Text = Strings.Get("Feed.Action.RackBackward");
            btn移动装料架.Text = Strings.Get("Feed.Action.MoveRack");

            label1.Text = Strings.Format("Feed.Label.SuctionGroup", 1);
            label2.Text = Strings.Format("Feed.Label.SuctionGroup", 2);
            label3.Text = Strings.Format("Feed.Label.SuctionGroup", 3);
            label4.Text = Strings.Format("Feed.Label.SuctionGroup", 4);
            label119.Text = Strings.Format("Feed.Label.Position", 1);
            label117.Text = Strings.Format("Feed.Label.Position", 2);
            label7.Text = Strings.Format("Feed.Label.Position", 3);
            label5.Text = Strings.Format("Feed.Label.Position", 4);
            label9.Text = label6.Text = unit;
            Text = Strings.Get("Feed.Title", "Feed");
        }

        private static string FormatFeedLength(double mm)
        {
            return MainFrm.FormatDisplayLengthWithUnit(mm);
        }

        private double ReleasePos1, ReleasePos2, ReleasePos3, ReleasePos4;//释放板材位置1,2,3,4

        private static FeedSpecConfig GetCurrentFeedSpec()
        {
            return FeedSpecConfig.FromConfiguredMachine(MainFrm.ConfigData[MainFrm.L1_GlobalSwitch + 9]);
        }

        public class PlateInfo
        {
            public int Index { get; set; }
            public int Width { get; set; }
            public int Length { get; set; }
            public double Thickness { get; set; }
            public int Quantity { get; set; }
            public int Groups { get; set; } // 每块板材所需的组数
            public int Batch { get; set; } // 一次折板需要送料的批次
            public int Total => Quantity * Groups; // 总数 = 数量 × 组数
        }
        List<PlateInfo> plates = new List<PlateInfo>();
        int FlodNum = 0;

        private void FrmFeed_Load(object sender, EventArgs e)
        {
            txb进料定位.Text = MainFrm.FormatDisplayLength(MainFrm.Hmi_rArray[57]);
            pos1.Text = MainFrm.FormatDisplayLength(MainFrm.Hmi_rArray[90]);
            pos2.Text = MainFrm.FormatDisplayLength(MainFrm.Hmi_rArray[91]);
            pos3.Text = MainFrm.FormatDisplayLength(MainFrm.Hmi_rArray[92]);
            pos4.Text = MainFrm.FormatDisplayLength(MainFrm.Hmi_rArray[93]);
            LoadDataFromFile(); // 加载数据

        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            txb进料位置.Text = MainFrm.FormatDisplayLength(MainFrm.Hmi_rArray[40]);
            sw吸盘1.BackgroundImage = MainFrm.Hmi_bArray[55] ? global::JSZW1000A.Properties.Resources.sw_左右小开关1 : global::JSZW1000A.Properties.Resources.sw_左右小开关0;
            sw吸盘2.BackgroundImage = MainFrm.Hmi_bArray[56] ? global::JSZW1000A.Properties.Resources.sw_左右小开关1 : global::JSZW1000A.Properties.Resources.sw_左右小开关0;
            sw吸盘3.BackgroundImage = MainFrm.Hmi_bArray[57] ? global::JSZW1000A.Properties.Resources.sw_左右小开关1 : global::JSZW1000A.Properties.Resources.sw_左右小开关0;
            //sw吸盘4.BackgroundImage = MainFrm.Hmi_bArray[58] ? global::JSZW1000A.Properties.Resources.sw_左右小开关1 : global::JSZW1000A.Properties.Resources.sw_左右小开关0;
        }

        private void btn确认_Click(object sender, EventArgs e)
        {
            try
            {
                var plates = new List<PlateInfo>();
                FeedSpecConfig feedSpec = GetCurrentFeedSpec();
                if (!feedSpec.HasTPoints)
                {
                    MessageBox.Show(Strings.Get(
                        "Feed.Error.FeedSpecMissingTPoints",
                        "当前规格后夹送参数未配置，无法计算自动送料位置。"));
                    return;
                }

                var layoutCalculator = new FeedLayoutCalculator(feedSpec);
                foreach (DataGridViewRow row in dataGridView1.Rows)
                {
                    if (row.IsNewRow) continue;

                    // 改进数据转换，使用TryParse避免格式错误
                    if (!int.TryParse(row.Cells["Index"].Value?.ToString(), out int index))
                    {
                        MessageBox.Show(Strings.Get("Feed.Error.InvalidIndex"));
                        return;
                    }

                    if (!MainFrm.TryParseDisplayLength(row.Cells["Width"].Value?.ToString(), out double widthMm))
                    {
                        MessageBox.Show(string.Format(System.Globalization.CultureInfo.InvariantCulture, Strings.Get("Feed.Error.InvalidWidth"), index));
                        return;
                    }

                    if (!FeedSpecConfig.IsWidthWithinRange(widthMm))
                    {
                        MessageBox.Show(string.Format(
                            System.Globalization.CultureInfo.InvariantCulture,
                            Strings.Get("Feed.Error.WidthOutOfRange", "板材{0}宽度必须在{1}至{2}之间"),
                            index,
                            FormatFeedLength(FeedSpecConfig.MinWidth),
                            FormatFeedLength(FeedSpecConfig.MaxWidth)));
                        return;
                    }

                    int width = Convert.ToInt32(Math.Round(widthMm, MidpointRounding.AwayFromZero));

                    if (!MainFrm.TryParseDisplayLength(row.Cells["Length"].Value?.ToString(), out double lengthMm))
                    {
                        MessageBox.Show(string.Format(System.Globalization.CultureInfo.InvariantCulture, Strings.Get("Feed.Error.InvalidLength"), index));
                        return;
                    }
                    int length = Convert.ToInt32(Math.Round(lengthMm, MidpointRounding.AwayFromZero));

                    if (!int.TryParse(row.Cells["Quantity"].Value?.ToString(), out int quantity))
                    {
                        MessageBox.Show(string.Format(System.Globalization.CultureInfo.InvariantCulture, Strings.Get("Feed.Error.InvalidQuantity"), index));
                        return;
                    }

                    if (!int.TryParse(row.Cells["GroupsNeeded"].Value?.ToString(), out int groups))
                    {
                        MessageBox.Show(string.Format(System.Globalization.CultureInfo.InvariantCulture, Strings.Get("Feed.Error.InvalidGroups"), index));
                        return;
                    }

                    if (!int.TryParse(row.Cells["Batch"].Value?.ToString(), out int batch))
                    {
                        MessageBox.Show(string.Format(System.Globalization.CultureInfo.InvariantCulture, Strings.Get("Feed.Error.InvalidBatch"), index));
                        return;
                    }

                    if (batch < 1)
                    {
                        MessageBox.Show(Strings.Get("Feed.Error.PlateCountRange1To4"));
                        return;
                    }

                    var plate = new PlateInfo
                    {
                        Index = index,
                        Width = width,
                        Length = length,
                        Thickness = MainFrm.ParseDisplayLengthOrZero(row.Cells["Thickness"].Value?.ToString()),
                        Quantity = quantity,
                        Groups = groups,
                        Batch = batch
                    };

                    // 校验长度
                    if (plate.Length < FeedSpecConfig.MinLength || plate.Length > feedSpec.MaxLength)
                    {
                        MessageBox.Show(Strings.Format(
                            "Feed.Error.LengthOutOfRange",
                            plate.Index,
                            FormatFeedLength(FeedSpecConfig.MinLength),
                            FormatFeedLength(feedSpec.MaxLength)));
                        return;
                    }

                    // 校验组数
                    if (plate.Groups < 1 || plate.Groups > feedSpec.MaxSuctionGroups)
                    {
                        MessageBox.Show(string.Format(
                            System.Globalization.CultureInfo.InvariantCulture,
                            Strings.Get("Feed.Error.GroupsOutOfSpecRange", "板材{0}组数需在 1 - {1}之间"),
                            plate.Index,
                            feedSpec.MaxSuctionGroups));
                        return;
                    }

                    int totalFeedWidth = plate.Width * plate.Groups;
                    if (totalFeedWidth > FeedSpecConfig.MaxWidth)
                    {
                        MessageBox.Show(string.Format(
                            System.Globalization.CultureInfo.InvariantCulture,
                            Strings.Get("Feed.Error.TotalFeedWidthOutOfRange", "板材{0}并排总宽度{1}超过最大允许宽度{2}"),
                            plate.Index,
                            FormatFeedLength(totalFeedWidth),
                            FormatFeedLength(FeedSpecConfig.MaxWidth)));
                        return;
                    }

                    // 更新表格数据
                    row.Cells["GroupsNeeded"].Value = plate.Groups;
                    row.Cells["Total"].Value = plate.Total;
                    int feedPlacementCount = plate.Groups * plate.Batch;
                    if (feedPlacementCount < 1 || feedPlacementCount > 4)
                    {
                        MessageBox.Show(Strings.Get("Feed.Error.PlateCountRange1To4"));
                        return;
                    }

                    FlodNum = feedPlacementCount;
                    var positions = layoutCalculator.CalculateReleasePositions(plate.Length, FlodNum);

                    ReleasePos1 = positions.ReleasePos1;
                    ReleasePos2 = positions.ReleasePos2;
                    ReleasePos3 = positions.ReleasePos3;
                    ReleasePos4 = positions.ReleasePos4;

                    pos1.Text = MainFrm.FormatDisplayLength(ReleasePos1);
                    pos2.Text = MainFrm.FormatDisplayLength(ReleasePos2);
                    pos3.Text = MainFrm.FormatDisplayLength(ReleasePos3);
                    pos4.Text = MainFrm.FormatDisplayLength(ReleasePos4);
                    plates.Add(plate);
                }
                AssignFirstRowToHmiArray();
                mf.AdsWritePlc();
                SaveDataToFile(); // 确认时额外保存
                MessageBox.Show(Strings.Get("Feed.Success.Assigned"));
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(System.Globalization.CultureInfo.InvariantCulture, Strings.Get("Feed.Error.Generic"), ex.Message));
            }
        }



        public (double ReleasePos1, double ReleasePos2, double ReleasePos3, double ReleasePos4)
            CalculateReleasePos(int length, int groupCount)
        {
            var positions = new FeedLayoutCalculator(GetCurrentFeedSpec()).CalculateReleasePositions(length, groupCount);
            return (positions.ReleasePos1, positions.ReleasePos2, positions.ReleasePos3, positions.ReleasePos4);
        }

        private void btn列表插入_Click(object sender, EventArgs e)
        {
            try
            {
                // 结束当前编辑（避免未提交的数据导致异常）
                if (dataGridView1.CurrentCell != null && dataGridView1.IsCurrentCellInEditMode)
                {
                    dataGridView1.EndEdit();
                }

                // 添加新行并自动生成序号
                int newIndex = 1;
                if (dataGridView1.Rows.Count > 0 && !dataGridView1.Rows[0].IsNewRow)
                {
                    newIndex = dataGridView1.Rows.Cast<DataGridViewRow>()
                        .Where(r => !r.IsNewRow)
                        .Max(r => Convert.ToInt32(r.Cells["Index"].Value)) + 1;
                }

                dataGridView1.Rows.Add(
                    newIndex,  // 序号
                    "",        // 长度（留空待输入）
                    "",        // 宽度（留空待输入）
                    "",        // 厚度（留空待输入）
                    "",        // 块数（留空待输入）
                    "",        // 组数（留空待输入）
                    "",        // 批次（留空待输入）
                    ""        // 总数（自动计算）
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(System.Globalization.CultureInfo.InvariantCulture, Strings.Get("Feed.Error.AddRowFailed"), ex.Message));
            }
        }

        private void AssignFirstRowToHmiArray()
        {
            // 检查数据行是否存在且不是新行
            if (dataGridView1.Rows.Count == 0 || dataGridView1.Rows[0].IsNewRow)
            {
                MessageBox.Show(Strings.Get("Feed.Error.NoValidRows"));
                return;
            }

            DataGridViewRow firstRow = dataGridView1.Rows[0];
            int startIndex = 90; // Hmi_iArray起始索引

            try
            {
                // 遍历前10列（索引90-95）
                for (int i = 0; i < 7; i++)
                {
                    // 检查列是否存在
                    if (i >= firstRow.Cells.Count)
                    {
                        MainFrm.Hmi_iArray[startIndex + i] = 0; // 填充默认值
                        continue;
                    }

                    object? cellValue = firstRow.Cells[i + 1].Value;
                    int parsedValue = 0;

                    if (cellValue != null)
                    {
                        string cellString = cellValue.ToString() ?? string.Empty;

                        // 特殊处理第四列（厚度列）
                        if (i == 0 || i == 1)
                        {
                            if (!MainFrm.TryParseDisplayLength(cellString, out double lengthMm))
                            {
                                MessageBox.Show(string.Format(System.Globalization.CultureInfo.InvariantCulture, Strings.Get("Feed.Error.InvalidIntegerColumn"), i + 1));
                                return;
                            }
                            parsedValue = (int)Math.Round(lengthMm);
                        }
                        else if (i == 2)
                        {
                            if (!MainFrm.TryParseDisplayLength(cellString, out double thicknessMm))
                            {
                                MessageBox.Show(string.Format(System.Globalization.CultureInfo.InvariantCulture, Strings.Get("Feed.Error.InvalidThicknessColumn"), i + 1));
                                return;
                            }
                            parsedValue = (int)Math.Round(thicknessMm * 10);
                        }
                        else // 其他列保持原有逻辑
                        {
                            if (!int.TryParse(cellString, out int result))
                            {
                                MessageBox.Show(string.Format(System.Globalization.CultureInfo.InvariantCulture, Strings.Get("Feed.Error.InvalidIntegerColumn"), i + 1));
                                return;
                            }
                            parsedValue = result;
                        }

                        // 溢出检查（所有列）
                        if (parsedValue < short.MinValue || parsedValue > short.MaxValue)
                        {
                            MessageBox.Show(string.Format(System.Globalization.CultureInfo.InvariantCulture, Strings.Get("Feed.Error.ValueOutOfRange"), i + 1, parsedValue));
                            return;
                        }
                    }

                    MainFrm.Hmi_iArray[startIndex + i] = (short)parsedValue;
                }

                MainFrm.Hmi_rArray[90] = (float)ReleasePos1;
                MainFrm.Hmi_rArray[91] = (float)ReleasePos2;
                MainFrm.Hmi_rArray[92] = (float)ReleasePos3;
                MainFrm.Hmi_rArray[93] = (float)ReleasePos4;
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(System.Globalization.CultureInfo.InvariantCulture, Strings.Get("Feed.Error.DataConversion"), ex.Message));
            }
        }


        private static readonly string DataFilePath = Path.Combine(Application.StartupPath, "FeedData.json");

        // 保存数据到文件
        private void SaveDataToFile()
        {
            var rows = new List<Dictionary<string, object>>();
            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                if (row.IsNewRow) continue;

                var rowData = new Dictionary<string, object>();
                rowData["LengthUnit"] = DisplayUnitManager.ToConfigToken(DisplayUnitManager.CurrentDisplayUnit);
                foreach (DataGridViewCell cell in row.Cells)
                {
                    string columnName = dataGridView1.Columns[cell.ColumnIndex].Name;
                    rowData[columnName] = cell.Value ?? string.Empty;
                }
                rows.Add(rowData);
            }

            string json = JsonConvert.SerializeObject(rows, Formatting.Indented);
            File.WriteAllText(DataFilePath, json);
        }

        // 从文件加载数据
        private void LoadDataFromFile()
        {
            if (!File.Exists(DataFilePath)) return;

            string json = File.ReadAllText(DataFilePath);
            var rows = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json) ?? new List<Dictionary<string, object>>();

            dataGridView1.Rows.Clear();
            foreach (var rowData in rows)
            {
                DisplayLengthUnit savedUnit = DisplayLengthUnit.Millimeter;
                if (rowData.TryGetValue("LengthUnit", out object? unitToken))
                {
                    savedUnit = string.Equals(unitToken?.ToString(), "mm", StringComparison.OrdinalIgnoreCase)
                        ? DisplayLengthUnit.Millimeter
                        : DisplayLengthUnit.Inch;
                }
                int rowIndex = dataGridView1.Rows.Add();
                foreach (DataGridViewCell cell in dataGridView1.Rows[rowIndex].Cells)
                {
                    string columnName = dataGridView1.Columns[cell.ColumnIndex].Name;
                    if (rowData.TryGetValue(columnName, out object? value))
                    {
                        if ((columnName == "Length" || columnName == "Width" || columnName == "Thickness")
                            && MainFrm.TryParseLengthByUnit(value?.ToString(), savedUnit, out double mmValue))
                        {
                            cell.Value = MainFrm.FormatDisplayLength(mmValue);
                        }
                        else
                        {
                            cell.Value = value;
                        }
                    }
                }
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            SaveDataToFile(); // 关闭时保存数据
            base.OnFormClosing(e);
        }

        private void sw吸盘1_Click(object sender, EventArgs e)
        {
            MainFrm.Hmi_bArray[55] = !MainFrm.Hmi_bArray[55];
            sw吸盘1.BackgroundImage = MainFrm.Hmi_bArray[55] ? global::JSZW1000A.Properties.Resources.sw_左右小开关1 : global::JSZW1000A.Properties.Resources.sw_左右小开关0;
            mf.AdsWritePlc();
        }

        private void sw吸盘2_Click(object sender, EventArgs e)
        {
            MainFrm.Hmi_bArray[56] = !MainFrm.Hmi_bArray[56];
            sw吸盘2.BackgroundImage = MainFrm.Hmi_bArray[56] ? global::JSZW1000A.Properties.Resources.sw_左右小开关1 : global::JSZW1000A.Properties.Resources.sw_左右小开关0;
            mf.AdsWritePlc();
        }

        private void sw吸盘3_Click(object sender, EventArgs e)
        {
            MainFrm.Hmi_bArray[57] = !MainFrm.Hmi_bArray[57];
            sw吸盘3.BackgroundImage = MainFrm.Hmi_bArray[57] ? global::JSZW1000A.Properties.Resources.sw_左右小开关1 : global::JSZW1000A.Properties.Resources.sw_左右小开关0;
            mf.AdsWritePlc();
        }

        private void sw吸盘4_Click(object sender, EventArgs e)
        {
            MainFrm.Hmi_bArray[58] = !MainFrm.Hmi_bArray[58];
            sw吸盘4.BackgroundImage = MainFrm.Hmi_bArray[58] ? global::JSZW1000A.Properties.Resources.sw_左右小开关1 : global::JSZW1000A.Properties.Resources.sw_左右小开关0;
            mf.AdsWritePlc();

        }
        private void button1_Click(object sender, EventArgs e)
        {
            this.Close();
        }



        private void btn列表_清除_Click(object sender, EventArgs e)
        {
            if (dataGridView1.CurrentRow == null || dataGridView1.CurrentRow.Index < 0)
                return;

            dataGridView1.Rows.Remove(dataGridView1.CurrentRow);
            if (dataGridView1.CurrentRow == null)       //删除之后为空,跳出
                return;
            //列表_更改序号及选中行(dataGridView1.CurrentRow.Index, dataGridView1.CurrentRow.Index);
        }

        private void btn_MouseDown(object sender, MouseEventArgs e)
        {
            Button btn = (Button)sender;
            if (btn.Name == "btn移动装料架") { MainFrm.Hmi_bArray[54] = true; mf.AdsWritePlc(); }
            else if (btn.Name == "btn料架前进") { MainFrm.Hmi_bArray[130] = true; mf.AdsWritePlc(); }
            else if (btn.Name == "btn料架后退") { MainFrm.Hmi_bArray[131] = true; mf.AdsWritePlc(); }

        }

        private void btn_MouseUp(object sender, MouseEventArgs e)
        {
            Button btn = (Button)sender;
            if (btn.Name == "btn移动装料架") { MainFrm.Hmi_bArray[54] = false; mf.AdsWritePlc(); }
            else if (btn.Name == "btn料架前进") { MainFrm.Hmi_bArray[130] = false; mf.AdsWritePlc(); }
            else if (btn.Name == "btn料架后退") { MainFrm.Hmi_bArray[131] = false; mf.AdsWritePlc(); }
        }

        private void txb进料定位_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                // 验证输入是否为有效的浮点数
                if (MainFrm.TryParseDisplayLength(txb进料定位.Text, out double valueMm))
                {
                    MainFrm.Hmi_rArray[57] = (float)valueMm;
                    txb进料定位.Text = MainFrm.FormatDisplayLength(MainFrm.Hmi_rArray[57]);
                    mf.AdsWritePlc1float(57, MainFrm.Hmi_rArray[57]);
                    MainFrm.ConfigData[MainFrm.L7_ManualOldSelect + 12] = MainFrm.Hmi_rArray[57];
                    mf.wrtConfigFile("[ManualOldSelect]", 12);
                }
                else
                {
                    MessageBox.Show(Strings.Get("Feed.Error.InvalidFeedPosition"));
                }
            }
        }


    }
}
