using System.Collections;
using System.Globalization;
using System.Text;
using TwinCAT.Ads;

namespace JSZW1000A
{
    public partial class MainFrm : Form
    {
        public const int AngleAdditTableCapacity = 400;
        public const int AngleAdditRangeCount = 30;
        public const int AngleAdditVisibleRows = 15;
        public const float AngleAdditOffsetMin = -180F;
        public const float AngleAdditOffsetMax = 180F;

        public struct AngleAddit
        {
            public string Type = "", Material = "", Strength = "", MachingGauging = "";
            public string Thickness = "";
            public float[] AngleRange = new float[50];      //前15个下翻补偿,后15个上翻补偿
            public AngleAddit()
            {
                for (int i = 0; i < 50; i++)
                {
                    AngleRange[i] = 0;
                }
            }
            public void setAngleRange(int i, float val)
            {
                AngleRange[i] = val;
            }
        }
        public static AngleAddit[] angleAddit = new AngleAddit[AngleAdditTableCapacity];

        public static AngleAddit CreateEmptyAngleAddit(string type = "")
        {
            AngleAddit item = new AngleAddit
            {
                Type = type,
                Material = "",
                Strength = "",
                Thickness = "",
                MachingGauging = ""
            };
            if (item.AngleRange == null || item.AngleRange.Length < AngleAdditRangeCount)
                item.AngleRange = new float[50];
            return item;
        }

        public static void EnsureAngleAdditItem(int index)
        {
            if (index < 0 || index >= angleAddit.Length)
                return;

            if (angleAddit[index].AngleRange == null || angleAddit[index].AngleRange.Length < AngleAdditRangeCount)
                angleAddit[index].AngleRange = new float[50];
            angleAddit[index].Type ??= "";
            angleAddit[index].Material ??= "";
            angleAddit[index].Strength ??= "";
            angleAddit[index].Thickness ??= "";
            angleAddit[index].MachingGauging ??= "";
        }

        public static void ClearAngleAdditCache()
        {
            for (int i = 0; i < angleAddit.Length; i++)
                angleAddit[i] = CreateEmptyAngleAddit();
        }

        public static int GetAngleAdditCount()
        {
            int count = 0;
            while (count < angleAddit.Length)
            {
                EnsureAngleAdditItem(count);
                if (string.IsNullOrWhiteSpace(angleAddit[count].Type))
                    break;
                count++;
            }
            return count;
        }

        public static bool IsValidAngleAdditIndex(int index)
        {
            return index >= 0 && index < GetAngleAdditCount();
        }

        public static string NormalizeAngleAdditType(string? type)
        {
            string normalized = (type ?? string.Empty).Trim();
            if (normalized.Length == 0)
                return "";
            if (!normalized.StartsWith("[", StringComparison.Ordinal))
                normalized = "[" + normalized;
            if (!normalized.EndsWith("]", StringComparison.Ordinal))
                normalized += "]";
            return normalized;
        }

        public static bool HasAngleAdditName(string type, int exceptIndex)
        {
            string normalized = NormalizeAngleAdditType(type);
            int count = GetAngleAdditCount();
            for (int i = 0; i < count; i++)
            {
                if (i == exceptIndex)
                    continue;
                if (string.Equals(NormalizeAngleAdditType(angleAddit[i].Type), normalized, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public static bool TryParseAngleAdditMeasuredOffset(string? text, out float value)
        {
            text = (text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(text))
            {
                value = 0;
                return true;
            }

            return float.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value)
                || float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        public static bool IsAngleAdditOffsetInRange(float value)
        {
            return value >= AngleAdditOffsetMin && value <= AngleAdditOffsetMax;
        }

        private static string FormatAngleAdditOffset(float value)
        {
            return value.ToString("F2", CultureInfo.CurrentCulture);
        }

        private static string FormatAngleAdditValueMessage(string templateKey, float value)
        {
            return string.Format(
                CultureInfo.CurrentCulture,
                Strings.Get(templateKey),
                FormatAngleAdditOffset(value));
        }

        private static string FormatAngleAdditRowMessage(string templateKey, string apronKey, int row, float value)
        {
            return string.Format(
                CultureInfo.CurrentCulture,
                Strings.Get(templateKey),
                Strings.Get(apronKey),
                row.ToString(CultureInfo.CurrentCulture),
                FormatAngleAdditOffset(value));
        }

        public static float GetAngleAdditMeasuredOffset(int index)
        {
            if (index < 0 || index >= angleAddit.Length)
                return 0;

            EnsureAngleAdditItem(index);
            return TryParseAngleAdditMeasuredOffset(angleAddit[index].MachingGauging, out float offset)
                ? offset
                : 0;
        }

        public static void ApplyAngleAdditToHmiArrays(int index)
        {
            TryApplyAngleAdditToHmiArrays(index, out _);
        }

        public static bool TryApplyAngleAdditToHmiArrays(int index, out string errorMessage)
        {
            if (!IsValidAngleAdditIndex(index))
            {
                errorMessage = Strings.Get("Setting.AngleMap.InvalidTable");
                return false;
            }

            EnsureAngleAdditItem(index);
            if (!TryParseAngleAdditMeasuredOffset(angleAddit[index].MachingGauging, out float measuredOffset))
            {
                errorMessage = Strings.Get("Setting.AngleMap.MeasuredOffsetNumeric");
                return false;
            }

            if (!IsAngleAdditOffsetInRange(measuredOffset))
            {
                errorMessage = FormatAngleAdditValueMessage("Setting.AngleMap.MeasuredOffsetOutOfRange", measuredOffset);
                return false;
            }

            for (int i = 0; i < AngleAdditVisibleRows; i++)
            {
                float bottomOffset = angleAddit[index].AngleRange[i];
                float topOffset = angleAddit[index].AngleRange[i + AngleAdditVisibleRows];
                float bottomEffectiveOffset = bottomOffset + measuredOffset;
                float topEffectiveOffset = topOffset + measuredOffset;

                if (!IsAngleAdditOffsetInRange(bottomOffset))
                {
                    errorMessage = FormatAngleAdditRowMessage("Setting.AngleMap.OffsetOutOfRange", "Setting.AngleMap.BottomApron", i + 1, bottomOffset);
                    return false;
                }

                if (!IsAngleAdditOffsetInRange(topOffset))
                {
                    errorMessage = FormatAngleAdditRowMessage("Setting.AngleMap.OffsetOutOfRange", "Setting.AngleMap.TopApron", i + 1, topOffset);
                    return false;
                }

                if (!IsAngleAdditOffsetInRange(bottomEffectiveOffset))
                {
                    errorMessage = FormatAngleAdditRowMessage("Setting.AngleMap.EffectiveOffsetOutOfRange", "Setting.AngleMap.BottomApron", i + 1, bottomEffectiveOffset);
                    return false;
                }

                if (!IsAngleAdditOffsetInRange(topEffectiveOffset))
                {
                    errorMessage = FormatAngleAdditRowMessage("Setting.AngleMap.EffectiveOffsetOutOfRange", "Setting.AngleMap.TopApron", i + 1, topEffectiveOffset);
                    return false;
                }

                Hmi_rArray[150 + i] = bottomEffectiveOffset;
                Hmi_rArray[170 + i] = topEffectiveOffset;
            }

            errorMessage = "";
            return true;
        }

        public static float SpringTop = 0, SpringBtm = 0;
        public static int Lang = 0;
        /// <summary>边挤压方式（与首尾 Angle 1–8 互斥；绘图录入后续专议）。</summary>
        public enum SquashMode
        {
            None = 0,
            /// <summary>中间挤压：中段单次压死边。</summary>
            Mid = 1,
            /// <summary>双挤压：连续两步挤压+二次后挡。</summary>
            Double = 2,
        }

        public struct LengAngle
        {
            public double Length;
            public double Angle;
            public double TaperWidth;
            public bool YinYang;
            public bool isRayAngle;
            public double RayAngle_R, RayAngle_Num;
            /// <summary>None=常规/外侧(端 Angle1–8)；Mid=中间挤压；Double=双挤压。</summary>
            public SquashMode 挤压方式;
        }
        public struct SemiAutoType
        {
            //public int UnClampHt, FoldType, ApronRetract, GripType;
            //public float Angle, Pos, SpringBack;
            public int 折弯序号;
            public int 行动类型, 松开高度, 折弯方向, 翻板收缩值, 抓取类型;
            public double 折弯角度, 后挡位置, 回弹值;
            /// <summary>0=首挤压，99=尾挤压，1..98=中段边（中间/双挤压）。</summary>
            public int 长角序号;
            public int 坐标序号;
            public int 重新抓取;
            public bool is色下;
            public double 锥度斜率;
            public int 操作提示;    //0:不需要操作 1:翻面 2:外侧挤压人工放钳口
            public int 内外选择;    //0:A-B(A在外侧)     1:B-A (B在外侧)
            /// <summary>ATT OutSideMode：折弯同步外压（HMI 决策；PLC 打包协议未扩字段前仅内存/步骤表保留）。</summary>
            public bool 同步外压;
            /// <summary>步骤所属挤压方式（HMI；不打包 PLC）。</summary>
            public SquashMode 挤压方式;
        }

        public struct OrderType
        {
            public double TopSpring = 0.0, BtmSpring = 0.0;
            public bool isSlitter = false;
            public bool 边做边分切启用 = false;
            public bool st逆序 = false, st色下 = false;
            // 盒形/闭合件标记：置位时允许生成器为避免闭合碰撞而引入翻面（如 CM01）；
            // 关闭时生成器优先无翻面折序（敞口件如 1234），仅当无翻面完全不可行才翻面。
            // 现有近碰模型无法自动区分盒形与帽形，故由该显式标记决定，不改碰撞安全校验。
            public bool 需翻面 = false;
            public double SlitterWid = 0;
            public double 边做边分切整板宽 = 0.0, 边做边分切前废料 = 0.0;
            public int 边做边分切块数 = 0;
            public string Name = "", Customer = "", MaterialName = "", Remark = "";
            public double Width = 0.0, Thickness = 0.0, SheetLength = 0.0;
            public LengAngle[] lengAngle = new LengAngle[100];
            public List<PointF> pxList = new List<PointF>();
            public List<SemiAutoType> lstSemiAuto = new List<SemiAutoType>();
            public bool isTaper = false;
            public double TaperWidth = 0.0, TaperLength = 0.0;
            public bool 显示朝向已初始化 = false;
            public double 显示起始角度 = 180.0;
            public bool 显示色面已初始化 = false;
            public bool 显示色下 = false;
            public readonly bool 当前显示色下 => 显示色面已初始化 ? 显示色下 : st色下;
            public bool 生产序列已生成 = false;
            public bool 半自动步骤已手动编辑 = false;
            public string SemiAutoPlanOrigin = "generated-selected";

            public OrderType()
            {
                for (int i = 0; i < 100; i++)
                {
                    lengAngle[i].Length = 0; lengAngle[i].Angle = 0; lengAngle[i].YinYang = false;
                    lengAngle[i].TaperWidth = 0.0;
                }
            }
            public void clr()
            {
                Name = ""; Customer = ""; MaterialName = ""; Remark = "";
                Width = 0.0; Thickness = 0.0; SheetLength = 0.0; SlitterWid = 0;
                边做边分切启用 = false;
                边做边分切整板宽 = 0.0;
                边做边分切前废料 = 0.0;
                边做边分切块数 = 0;
                pxList.Clear();
                lstSemiAuto.Clear();
                显示朝向已初始化 = false;
                显示起始角度 = 180.0;
                显示色面已初始化 = false;
                显示色下 = false;
                半自动步骤已手动编辑 = false;
                SemiAutoPlanOrigin = "generated-selected";
                for (int i = 0; i < 100; i++)
                {
                    lengAngle[i].Length = 0; lengAngle[i].Angle = 0; lengAngle[i].YinYang = false;
                    lengAngle[i].TaperWidth = 0.0;
                }

            }
        }
        public static List<OrderType> GblOrder = new List<OrderType>();
        public static OrderType CurtOrder = new OrderType();
        public static List<PointF> QuickDrawList = new List<PointF>();

        public static double[] SlopeAngle = new double[100];

        public SubWindows.SubOPManual subOPManual = null!;
        public SubWindows.SubOPSetting subOPSetting = null!;
        public SubWindows.SubOPSlitter subOPSlitter = null!;
        public SubWindows.SubOPLibrary subOPLibrary = null!;
        public SubWindows.SubOPAutoSet subOPAutoSet = null!;
        public SubWindows.SubOPAuto subOPAuto1 = null!;
        public SubWindows.SubOPAutoDraw subOPAutoDraw = null!;
        public SubWindows.SubOPAutoView subOPAutoView = null!;
        private const string FoldPreviewButtonModePreview = "preview";
        private const string FoldPreviewButtonModeLayout = "layout";
        private const int AutoWorksheetQuickDraw = 0;
        private const int AutoWorksheetSetup = 1;
        private const int AutoWorksheetPreview = 2;
        private const int AutoWorksheetProduction = 3;

        private enum SemiAutoSendSource
        {
            FoldPreview = 0,
            EngineeringSetup = 1,
            FoldLayout = 2
        }

        // 未挂载自动页面时保持旧的“当前正式方案”语义；页面入口会显式覆盖此状态。
        private SemiAutoSendSource currentSemiAutoSendSource = SemiAutoSendSource.FoldPreview;
        public SubWindows.SubCheckItem SubCheckItem = null!;


        //ADS
        private ArrayList notificationHandles = null!;
        private TcAdsClient adsClient = null!;
        //private static readonly bool LegacyAdsConnectDisabled = false;   //屏蔽PLC连接 true屏蔽；false启用（调试用）
        private static readonly bool LegacyAdsConnectDisabled = true;   //屏蔽PLC连接 true屏蔽；false启用（调试用）
        public static bool AdsConn;
        public int hbb1;
        private int H_bArray, H_iArray, H_rArray;     //PLC变量对应的句柄
        private int H_iSemiAuto, H_iSemiAutoExt, H_iSemiAutoExtStatus, H_iAuto, H_rSlitter;     //PLC变量对应的句柄
        private int H_iAngleMapTop, H_iAngleMapBtm, H_iHeightMap;
        private int H_rAdvPara;
        private short semiAutoDownloadToken;

        static public bool[] Hmi_bArray = new bool[300];
        static public Int16[] Hmi_iArray = new Int16[300];
        static public float[] Hmi_rArray = new float[300];

        // 半自动步骤表：100 步 × 10 int/步 = 1000。与 PLC GVL.Hmi_iSemiAuto AT%MW8000:ARRAY[0..999] 一一对应
        // （占 MW8000–8999，紧邻 AdvPara@MW9000，无重叠）。改此尺寸须同步 5 个 PLC 工程的 GVL 并重新下装。
        static public Int16[] Hmi_iSemiAuto = new Int16[1000];
        // 可选的半自动工艺扩展协议。旧十字段保持原义；旧 PLC 不提供对应符号时仅拒绝需要扩展能力的工艺。
        static public Int16[] Hmi_iSemiAutoExt = new Int16[SemiAutoProtocolExtensionLength];
        static public Int16[] Plc_iSemiAutoExtStatus = new Int16[SemiAutoProtocolStatusLength];
        static public Int16[] Hmi_iAuto = new Int16[300];
        static public float[] Hmi_rSlitter = new float[30];
        static public Int16[] Hmi_iAngleMapTop = new Int16[200];
        static public Int16[] Hmi_iAngleMapBtm = new Int16[200];
        static public Int16[] Hmi_iHeightMap = new Int16[400];
        static public Int16[] Hmi_iAngleMap = new Int16[200];
        static public float[] Hmi_rAdvPara = new float[100];      //进阶参数

        static public bool gbl_BootOK = false;

        static public int[] cfg_GlobalSwitch = new int[20];
        static public float[] cfg_ClampHeight = new float[20];
        static public float[] cfg_BackgaugeApron = new float[20];
        static public float[] cfg_PresetLengths = new float[20];
        static public float[] cfg_PresetAngles = new float[20];
        static public float[] cfg_MachineSetup = new float[20];
        static public float[] cfg_ManualOldSelect = new float[20];
        static public string[] Materials = new string[10];

        //ConfigData,所有下标定义为CONST
        static public float[] ConfigData = new float[200];
        static public string[] ConfigStr = new string[200];
        //以下CONST变量的值,为Config.ini文件中  对应行号-1
        public const int L1_GlobalSwitch = 0, L2_ClampHeight = 12, L3_BackgaugeApron = 21;
        public const int L4_PresetLengths = 42, L5_PresetAngles = 54, L6_MachineSetup = 66, L7_ManualOldSelect = 77, L8_AutoFeedPara = 91, L9_OtherConfig = 96;
        public const int FeedOffsetHmiRealIndex = 131;
        public const int FeedPositionHmiRealIndex = 132;
        public const int SetMoveFeedHmiRealIndex = 133;
        public const int ClampFeedPositionHmiRealIndex = 134;
        public const int ReleasePositionOffsetHmiRealIndex = 135;
        public const int ReleasePositionOffsetConfigOffset = 10;
        public const float DefaultReleasePositionOffset = 100.0F;




        public MainFrm()
        {
            InitializeComponent();


        }

        // 定义你的密码（也可以从配置文件读取）
        //private const string SETTING_PASSWORD = "84880388";


        private void btn导航_设置_Click(object sender, EventArgs e)
        {
            //// 初始化登录框状态
            //tbload.Text = "";           // 清空旧密码
            //tbload.PasswordChar = '*';  // 设置掩码（输入时显示星号）
            //plload.Visible = true;      // 显示登录面板
            //plload.BringToFront();      // 确保面板在最上层
            //tbload.Focus();             // 让光标自动进入输入框

            LoadSettingPage();      // 执行原先的跳转逻辑
        }

        private void tbload_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                plload.Visible = false;      // 隐藏登录面板
            }
        }

        private void btn登录_Click(object sender, EventArgs e)
        {
            //string inputPwd = tbload.Text.Trim(); // 获取输入并去除空格

            //if (inputPwd == SETTING_PASSWORD)
            //{
            //    // 密码正确
            //    plload.Visible = false; // 隐藏登录框
            //    LoadSettingPage();      // 执行原先的跳转逻辑
            //}
            //else
            //{
            //    // 密码错误
            //    MessageBox.Show("密码错误，请重试！", "验证失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            //    plload.Visible = false;      // 隐藏登录面板
            //    //tbload.SelectAll();     // 选中错误的密码方便重输
            //    //tbload.Focus();
            //}
        }

        public void ShowSettingPage()
        {
            LoadSettingPage();
        }

        public void ShowHydraulicSettingPage()
        {
            SubWindows.SubOPHydraulic subOPHydraulic = new SubWindows.SubOPHydraulic(this);
            subOPHydraulic.Show();
            ShowSubWindow(subOPHydraulic);
        }

        private void LoadSettingPage()
        {
            // 创建 SubOPSetting 实例并设置相关属性
            SubWindows.SubOPSetting subOPSetting = new SubWindows.SubOPSetting();
            subOPSetting.mf = this;
            // 显示 SubOPSetting 窗口
            subOPSetting.Show();

            // 清空 gpbSubWin 控件集合，并添加 subOPSetting 控件
            ShowSubWindow(subOPSetting);

            // 设置按钮的前景色
            btn导航_设置.ForeColor = Color.FromArgb(96, 176, 255);
            // 注意：这里要把其他按钮变回白色
            btn导航_手动.ForeColor = btn导航_自动.ForeColor = btn导航_库.ForeColor = btn导航_分条.ForeColor = Color.White;

            // 隐藏多个面板和按钮
            pnl锥度设定.Visible = false;
            pnl自动4视图.Visible = pnl角度尺寸.Visible = btn折弯预览.Visible = btn重置视图.Visible = false;
            btn三维.Visible = btn发送到半自动.Visible = btn旋转.Visible = btn颜色侧翻.Visible = false;
            btn构图完成.Visible = btn保存.Visible = btn另存为.Visible = btn手动强制.Visible = btnFeed.Visible = btnOutFeed.Visible = false;
        }

        private void btn导航_分条_Click(object sender, EventArgs e)
        {
            // 创建 SubOPSlitter 实例并传入当前对象
            subOPSlitter = new SubWindows.SubOPSlitter(this);
            // 显示 SubOPSlitter 窗口
            subOPSlitter.Show();

            // 清空 gpbSubWin 中的控件并添加 SubOPSlitter 控件
            ShowSubWindow(subOPSlitter);

            // 设置按钮颜色，点击的按钮设置为指定颜色，其他导航按钮设置为白色
            btn导航_分条.ForeColor = Color.FromArgb(96, 176, 255);
            btn导航_手动.ForeColor = btn导航_自动.ForeColor = btn导航_库.ForeColor = btn导航_设置.ForeColor = Color.White;

            // 隐藏多个面板和按钮
            pnl锥度设定.Visible = false;
            pnl自动4视图.Visible = pnl角度尺寸.Visible = btn折弯预览.Visible = btn重置视图.Visible = false;
            btn三维.Visible = btn发送到半自动.Visible = btn旋转.Visible = btn颜色侧翻.Visible = false;
            btn构图完成.Visible = btn保存.Visible = btn另存为.Visible = btn手动强制.Visible = btnFeed.Visible = btnOutFeed.Visible = false;
        }

        public void ShowIoDiagnosticsPage()
        {
            SubWindows.SubOPIO subOPIO = new(this);
            subOPIO.Show();
            ShowSubWindow(subOPIO);

            pnl锥度设定.Visible = false;
            pnl自动4视图.Visible = pnl角度尺寸.Visible = btn折弯预览.Visible = btn重置视图.Visible = false;
            btn三维.Visible = btn发送到半自动.Visible = btn旋转.Visible = btn颜色侧翻.Visible = false;
            btn构图完成.Visible = btn保存.Visible = btn另存为.Visible =
            btn手动强制.Visible = btnFeed.Visible = btnOutFeed.Visible = false;
        }

        private void 导航_CheckItem()
        {
            // 创建 SubCheckItem 实例并传入当前对象
            SubCheckItem = new SubWindows.SubCheckItem(this);
            // 显示 SubCheckItem 窗口
            SubCheckItem.Show();

            // 清空 gpbSubWin 中的控件并添加 SubCheckItem 控件
            ShowSubWindow(SubCheckItem);

            // 显示 btn条款确定 按钮
            btn条款确定.Visible = true;

            // 隐藏部分按钮和面板
            btn手动强制.Visible = btnFeed.Visible = btnOutFeed.Visible = btn保存.Visible = btn另存为.Visible = panel9.Visible = false;

            // 隐藏面板和设置按钮颜色
            pnl锥度设定.Visible = false;
            btn导航_手动.ForeColor = Color.FromArgb(96, 176, 255);
            btn导航_自动.ForeColor = btn导航_库.ForeColor = btn导航_设置.ForeColor = btn导航_分条.ForeColor = Color.White;

            // 隐藏多个面板和按钮
            pnl自动4视图.Visible = pnl角度尺寸.Visible = btn折弯预览.Visible = btn重置视图.Visible = btnFeed.Visible = btnOutFeed.Visible = false;
            btn三维.Visible = btn发送到半自动.Visible = btn旋转.Visible = btn颜色侧翻.Visible = btn构图完成.Visible = false;
        }

        private void btn导航_手动_Click(object sender, EventArgs e)
        {
            fun导航_手动();
        }
        private void fun导航_手动()
        {
            // 创建 SubOPManual 实例并传入当前对象
            subOPManual = new SubWindows.SubOPManual(this);
            // 显示 SubOPManual 窗口
            subOPManual.Show();

            // 清空 gpbSubWin 中的控件并添加 SubOPManual 控件
            ShowSubWindow(subOPManual);

            // 显示部分按钮和面板
            panel9.Visible = btn手动强制.Visible = btnOutFeed.Visible = btn保存.Visible = btn另存为.Visible = true;

            // 隐藏面板并设置按钮颜色
            pnl锥度设定.Visible = false;
            btn导航_手动.ForeColor = Color.FromArgb(96, 176, 255);
            btn导航_自动.ForeColor = btn导航_库.ForeColor = btn导航_设置.ForeColor = btn导航_分条.ForeColor = Color.White;

            // 隐藏多个面板和按钮
            pnl自动4视图.Visible = pnl角度尺寸.Visible = btn折弯预览.Visible = btn重置视图.Visible =  false;
            btn三维.Visible = btn发送到半自动.Visible = btn旋转.Visible = btn颜色侧翻.Visible = btn构图完成.Visible = false;

            btnFeed.Visible = (ConfigData[L1_GlobalSwitch + 10] > 0);
            btnOutFeed.ForeColor = Color.White;
            
        }

        private void btn导航_自动_Click(object sender, EventArgs e)
        {
            // 自动按钮入口与分度盘/库双击/绘图返回统一，全部交给切入自动1收口 UI 状态。
            切入自动1(false, false);
        }

        private void btn导航_库_Click(object sender, EventArgs e)
        {
            // 创建 SubOPLibrary 实例并传入当前对象
            subOPLibrary = new SubWindows.SubOPLibrary(this);
            // 显示 SubOPLibrary 窗口
            subOPLibrary.Show();

            // 清空 gpbSubWin 中的控件并添加 SubOPLibrary 控件
            ShowSubWindow(subOPLibrary);

            // 设置按钮颜色，点击的按钮设置为指定颜色，其他导航按钮设置为白色
            btn导航_库.ForeColor = Color.FromArgb(96, 176, 255);
            btn导航_自动.ForeColor = btn导航_手动.ForeColor = btn导航_设置.ForeColor = btn导航_分条.ForeColor = Color.White;

            // 隐藏面板和按钮
            pnl锥度设定.Visible = false;
            pnl自动4视图.Visible = pnl角度尺寸.Visible = btn折弯预览.Visible = btn重置视图.Visible = false;
            btn三维.Visible = btn发送到半自动.Visible = btn旋转.Visible = btn颜色侧翻.Visible = btn构图完成.Visible = btn手动强制.Visible = btnFeed.Visible = btnOutFeed.Visible = false;
        }

        public bool b条款确认 = false;

        private void btn条款确定_Click(object sender, EventArgs e)
        {
            b条款确认 = true;
            if (b条款确认)
            {
                EnterMainManualPage();
            }
            else
            {
                MessageBox.Show(Strings.Get("MainFrm.StartupCheckRequired"));
            }

        }
        private void InitAct()
        {
            MainFrm.Hmi_bArray[0] = true;
            MainFrm.Hmi_bArray[1] = true;

            ClearAngleAdditCache();
            CurtOrder.lengAngle = new LengAngle[100];
            LoadParaFile(1);
            LoadInitSet();
            LoadOrderFile(MainFrm.ConfigStr[1]);
            setLang();

            RefreshAngleAdditMaterialList(Convert.ToInt32(MainFrm.Hmi_rArray[56]));

            AdsConnEx();
            timer1s.Start();
        }

        private void RefreshMainModeOverlays()
        {
            bool showSingleDualOverlay = LocalizationManager.CurrentLanguage != AppLanguage.ZhCn;
            bool showWeightOverlay = LocalizationManager.CurrentLanguage == AppLanguage.FrFr
                || LocalizationManager.CurrentLanguage == AppLanguage.RuRu;

            lbl单工覆盖.Text = Strings.Get("MainFrm.Mode.Simplex");
            lbl双工覆盖.Text = Strings.Get("MainFrm.Mode.Duplex");
            lbl轻型覆盖.Text = Strings.Get("MainFrm.Mode.Light");
            lbl重型覆盖.Text = Strings.Get("MainFrm.Mode.Heavy");

            Font singleDualFont = LocalizationManager.CurrentLanguage == AppLanguage.RuRu
                ? new Font("Calibri", 13F, FontStyle.Bold)
                : new Font("Calibri", 14F, FontStyle.Bold);
            Font weightFont = LocalizationManager.CurrentLanguage == AppLanguage.RuRu
                ? new Font("Calibri", 13F, FontStyle.Bold)
                : new Font("Calibri", 14F, FontStyle.Bold);

            lbl单工覆盖.Font = singleDualFont;
            lbl双工覆盖.Font = singleDualFont;
            lbl轻型覆盖.Font = weightFont;
            lbl重型覆盖.Font = weightFont;

            lbl单工覆盖.Visible = showSingleDualOverlay;
            lbl双工覆盖.Visible = showSingleDualOverlay;
            lbl轻型覆盖.Visible = showWeightOverlay;
            lbl重型覆盖.Visible = showWeightOverlay;

            RefreshMainModeOverlayState();
        }

        private void RefreshMainModeOverlayState()
        {
            Color selectedColor = Color.FromArgb(96, 176, 255);
            Color idleColor = Color.FromArgb(230, 230, 230);

            lbl单工覆盖.ForeColor = MainFrm.Hmi_bArray[0] ? idleColor : selectedColor;
            lbl双工覆盖.ForeColor = MainFrm.Hmi_bArray[0] ? selectedColor : idleColor;
            lbl轻型覆盖.ForeColor = MainFrm.Hmi_bArray[1] ? selectedColor : idleColor;
            lbl重型覆盖.ForeColor = MainFrm.Hmi_bArray[1] ? idleColor : selectedColor;
        }

        public void setLang()
        {
            LocalizationManager.ApplyResources(this);

            if (MainFrm.Lang == 0)
            {
                lb下导_模式.Font = new System.Drawing.Font("微软雅黑", 18F);
                lb下导_夹钳高度.Font = new System.Drawing.Font("微软雅黑", 12F);
                lb下导_角度.Font = new System.Drawing.Font("Microsoft YaHei UI", 12F);
                lbPLC消息.Font = new System.Drawing.Font("Microsoft YaHei UI", 12.75F);
                btnMsgClr.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
                lb油泵A.Font = lb油泵B.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F);

                btn导航_自动.Font = btn导航_手动.Font = new System.Drawing.Font("微软雅黑", 20F);
                btn导航_库.Font = btn导航_设置.Font = btn导航_分条.Font = new System.Drawing.Font("微软雅黑", 16F);

                lb自动_折弯生产.Font = lb自动_折弯预览.Font = lb自动_工作单设定.Font = lb自动_快速构图.Font =
                lb工作单_角度尺寸.Font = lb工作单_角度.Font = lb工作单_尺寸.Font = lb工作单_比例.Font = new System.Drawing.Font("宋体", 12.75F);
                lb锥度设定.Font = lb锥度设定状态.Font = new System.Drawing.Font("宋体", 11.25F);

                btn条款确定.Font = btn构图完成.Font = btn手动强制.Font = btnFeed.Font = btnOutFeed.Font =
                btn折弯预览.Font = btn重置视图.Font = btn三维.Font = btn发送到半自动.Font = btn旋转.Font = btn颜色侧翻.Font = btn保存.Font =
                btn另存为.Font = new System.Drawing.Font("宋体", 10F);
                lbOilLevel.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F);
            }
            else
            {
                lb下导_模式.Font = new System.Drawing.Font("Calibri", 16);
                lb下导_夹钳高度.Font = new System.Drawing.Font("Calibri", 11F);
                lb下导_角度.Font = new System.Drawing.Font("Calibri", 12F);
                lbPLC消息.Font = new System.Drawing.Font("Calibri", 12.75F);
                btnMsgClr.Font = new System.Drawing.Font("Calibri", 9F);
                lb油泵A.Font = lb油泵B.Font = new System.Drawing.Font("Calibri", 10F);

                btn导航_自动.Font = btn导航_手动.Font = new System.Drawing.Font("Calibri", 16F);
                btn导航_库.Font = btn导航_设置.Font = btn导航_分条.Font = new System.Drawing.Font("Calibri", 14F);

                lb自动_折弯生产.Font = lb自动_折弯预览.Font = lb自动_工作单设定.Font = lb自动_快速构图.Font =
                lb工作单_角度尺寸.Font = lb工作单_角度.Font = lb工作单_尺寸.Font = lb工作单_比例.Font = lb锥度设定.Font = new System.Drawing.Font("Calibri", 11F);

                btn条款确定.Font = btn构图完成.Font = btn手动强制.Font = btnFeed.Font = btnOutFeed.Font = btn折弯预览.Font = btn重置视图.Font = btn三维.Font = btn发送到半自动.Font = btn旋转.Font = btn颜色侧翻.Font = btn保存.Font =
                btn另存为.Font = new System.Drawing.Font("Calibri", 10F);
                lbOilLevel.Font = new System.Drawing.Font("Calibri", 10F);
            }
            btn条款确定.Text = Strings.Get("MainFrm.Action.Confirm");
            lb下导_模式.Text = Strings.Get("MainFrm.Footer.Mode");
            lb下导_夹钳高度.Text = Strings.Get("MainFrm.Footer.ClampHeight");
            lb下导_角度.Text = Strings.Get("MainFrm.Footer.Angle");
            lbPLC消息.Text = Strings.Get("MainFrm.Status.PlcMessage");
            btnMsgClr.Text = Strings.Get("MainFrm.Action.ClearMessage");
            lb油泵A.Text = Strings.Get("MainFrm.Status.PumpA");
            lb油泵B.Text = Strings.Get("MainFrm.Status.PumpB");
            lbTSlide.Text = Strings.Get("MainFrm.Status.TopSlide");
            lbTFold.Text = Strings.Get("MainFrm.Status.TopFold");
            lbBSlide.Text = Strings.Get("MainFrm.Status.BottomSlide");
            lbBFold.Text = Strings.Get("MainFrm.Status.BottomFold");
            lbServoRdy.Text = Strings.Get("MainFrm.Status.Servo");
            lbCoupling.Text = Strings.Get("MainFrm.Status.Couple");
            lb钳口移动R.Text = Strings.Get("MainFrm.Status.ClampMoveRear");
            lb钳口移动F.Text = Strings.Get("MainFrm.Status.ClampMoveFront");
            lb钳口移动M.Text = Strings.Get("MainFrm.Status.ClampMoveMiddle");
            btn导航_自动.Text = Strings.Get("MainFrm.Nav.Auto");
            btn导航_手动.Text = Strings.Get("MainFrm.Nav.Manual");
            btn导航_库.Text = Strings.Get("MainFrm.Nav.Library");
            btn导航_设置.Text = Strings.Get("MainFrm.Nav.Setup");
            btn导航_分条.Text = Strings.Get("MainFrm.Nav.Slitter");
            lb自动_折弯生产.Text = Strings.Get("MainFrm.Section.Production");
            lb自动_折弯预览.Text = Strings.Get("MainFrm.Section.FoldPreview");
            lb自动_工作单设定.Text = Strings.Get("MainFrm.Section.JobSetup");
            lb自动_快速构图.Text = Strings.Get("MainFrm.Section.QuickDraw");
            lb工作单_角度尺寸.Text = Strings.Get("MainFrm.Worksheet.AnglesDimensions");
            lb工作单_角度.Text = Strings.Get("MainFrm.Worksheet.Angles");
            lb工作单_尺寸.Text = Strings.Get("MainFrm.Worksheet.Dimensions");
            lb工作单_比例.Text = Strings.Get("MainFrm.Worksheet.Scaled");
            lb锥度设定.Text = Strings.Get("MainFrm.Taper.Setup");
            lb锥度单位.Text = GetLengthUnitLabel();
            string unitTag = "[" + GetLengthUnitLabel() + "]";
            label25.Text = label23.Text = label18.Text = label16.Text = label14.Text = label10.Text = label8.Text = label5.Text = label13.Text = unitTag;
            lb锥度设定状态.Text = Strings.Get("MainFrm.Taper.Off");
            btn构图完成.Text = Strings.Get("MainFrm.Action.Done");
            btn手动强制.Text = Strings.Get("MainFrm.Action.ManualForce");
            btn折弯预览.Text = Strings.Get("MainFrm.Action.FoldPreview");
            btn重置视图.Text = Strings.Get("MainFrm.Action.ResetView");
            btn三维.Text = Strings.Get("MainFrm.Action.Workpiece3D");
            btn发送到半自动.Text = Strings.Get("MainFrm.Action.SendSemiAuto");
            btnFeed.Text = Strings.Get("MainFrm.Action.Feed");
            btnOutFeed.Text = Strings.Get("MainFrm.Action.OutFeed");
            btn旋转.Text = Strings.Get("MainFrm.Action.Rotate");
            btn颜色侧翻.Text = Strings.Get("MainFrm.Action.ColorSideFlip");
            btn保存.Text = Strings.Get("MainFrm.Action.Save");
            btn另存为.Text = Strings.Get("MainFrm.Action.SaveAs");
            UpdateFormalPlanActionButtonTexts();
            RefreshMainModeOverlays();
        }

        private void UpdateFormalPlanActionButtonTexts()
        {
            btn重置视图.Text = Strings.Get("MainFrm.Action.ResetView");
            btn发送到半自动.Text = Strings.Get("MainFrm.Action.SendSemiAuto");
            btn保存.Text = Strings.Get("MainFrm.Action.Save");
        }

        private void MainFrm_Load(object sender, EventArgs e)
        {
            subOPSlitter = new SubWindows.SubOPSlitter(this);

            LoadParaFile(0);
            MainFrm.Lang = LocalizationManager.ToLegacyLanguageId(LocalizationManager.CurrentLanguage);
            setLang();
            导航_CheckItem();
            AdsConnEx();
        }


        //string path1 = @"C:\Jing Gong Flashings\OrderLibrary.txt";
        string path = MainFrm.ConfigStr[1];
        string path2 = RuntimeConfigPaths.MainConfigFile;
        string path3 = RuntimeConfigPaths.AngleAdditFile;

        public void LoadOrderFile(string path)
        {
            GblOrder.Clear();
            string[] iniFiles = Directory.GetFiles(path, "*.ini");
            foreach (string file in iniFiles)
            {
                string content = File.ReadAllText(file);
                string contentWithoutNewLines = content.Replace("\r\n", "").Replace("\n", "").Replace(" ", "");
                if (string.IsNullOrEmpty(contentWithoutNewLines))
                    continue;
                string[] separators = { ",", ":" };
                string[] s1 = contentWithoutNewLines.Split(separators, StringSplitOptions.RemoveEmptyEntries);

                OrderType odr1 = new OrderType();
                odr1.Name = s1[1].Replace("\"", "").Trim();
                odr1.Width = Convert.ToDouble(s1[3]);
                odr1.SheetLength = Convert.ToDouble(s1[5]);
                odr1.Thickness = Convert.ToDouble(s1[7]);
                odr1.MaterialName = s1[9].Replace("\"", "");
                odr1.Customer = s1[11].Replace("\"", "");
                odr1.Remark = s1[13].Replace("\"", "");
                odr1.isTaper = Convert.ToBoolean(s1[15].Replace("\"", ""));
                odr1.TaperLength = Convert.ToDouble(s1[17]);
                if (s1.Length > 19)
                    DeserializeInlineSlitReserve(s1[19].Replace("\"", ""), ref odr1);
                if (s1.Length > 21)
                    DeserializeSemiAutoPlanReserve(s1[21].Replace("\"", ""), ref odr1);

                SemiAutoType odrSemi = new SemiAutoType();

                int i = 23;
                while (s1[i].Trim() != "pxList")
                {
                    string[] s2 = s1[i].Split("/");

                    odrSemi.折弯序号 = (i - 22);
                    odrSemi.行动类型 = NormalizeSemiAutoActionType(Convert.ToInt32(s2[0]));
                    odrSemi.折弯方向 = Convert.ToInt32(s2[1]);
                    odrSemi.折弯角度 = Math.Round(Convert.ToSingle(s2[2]), 3);
                    odrSemi.回弹值 = Math.Round(Convert.ToSingle(s2[3]), 2);
                    odrSemi.后挡位置 = Math.Round(Convert.ToSingle(s2[4]), 2);
                    odrSemi.抓取类型 = Convert.ToInt32(s2[5]);
                    odrSemi.松开高度 = Convert.ToInt32(s2[6]);
                    odrSemi.翻板收缩值 = Convert.ToInt32(s2[7]);
                    odrSemi.重新抓取 = Convert.ToInt32(s2[8]);
                    ReadExtendedSemiAutoFields(s2, ref odrSemi);
                    odr1.lstSemiAuto.Add(odrSemi);
                    i++;
                }
                i++;
                while (s1[i].Trim() != "LengthAngle")
                {
                    string[] s2 = s1[i].Split('/');
                    if (s2.Length >= 2)
                    {
                        if (float.TryParse(s2[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float x)
                            && float.TryParse(s2[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float y))
                        {
                            odr1.pxList.Add(new PointF(x, y));
                        }
                        else
                        {
                            // 记录/跳过错误项，避免抛出异常
                            // e.g. Log($"Invalid pxList entry: {s1[i]} in file {file}");
                        }
                    }
                    i++;
                }
                i++;
                int j = 0;
                while (i < s1.Length - 1)
                {
                    string[] s2 = s1[i].Split("/");

                    odr1.lengAngle[j].Length = Convert.ToDouble(s2[0]);
                    odr1.lengAngle[j].TaperWidth = Convert.ToDouble(s2[1]);
                    odr1.lengAngle[j].Angle = Convert.ToDouble(s2[2]);
                    if (s2.Length > 3 && int.TryParse(s2[3], out int squashMode))
                        odr1.lengAngle[j].挤压方式 = (SquashMode)squashMode;
                    i++; j++;
                }
                string[] s22 = s1[i].Split("/");
                odr1.lengAngle[99].Length = Convert.ToDouble(s22[0]);
                odr1.lengAngle[99].TaperWidth = Convert.ToDouble(s22[1]);
                odr1.lengAngle[99].Angle = Convert.ToDouble(s22[2]);
                if (s22.Length > 3 && int.TryParse(s22[3], out int tailSquashMode))
                    odr1.lengAngle[99].挤压方式 = (SquashMode)tailSquashMode;
                BackfillLegacySemiAutoMetadata(ref odr1);

                GblOrder.Add(odr1);

            }


        }
        public void LoadOrderFile000()
        {
            if (File.Exists(path))
            {
                GblOrder.Clear();
                string[] lines = System.IO.File.ReadAllLines(path, Encoding.Default);
                //依次读取每行数据
                foreach (string s in lines)
                {
                    if (string.IsNullOrEmpty(s))
                        continue;
                    string[] separators = { ",", ":" };
                    string[] s1 = s.Split(separators, StringSplitOptions.RemoveEmptyEntries);

                    OrderType odr1 = new OrderType();
                    odr1.Name = s1[1].Replace("\"", "").Trim(); odr1.Width = Convert.ToDouble(s1[3]); odr1.SheetLength = Convert.ToDouble(s1[5]);
                    odr1.Thickness = Convert.ToDouble(s1[7]);
                    odr1.MaterialName = s1[9].Replace("\"", "");
                    odr1.Customer = s1[11].Replace("\"", "");
                    odr1.Remark = s1[13].Replace("\"", "");
                    odr1.isTaper = Convert.ToBoolean(s1[15].Replace("\"", ""));
                    odr1.TaperLength = Convert.ToDouble(s1[17]);
                    if (s1.Length > 19)
                        DeserializeInlineSlitReserve(s1[19].Replace("\"", ""), ref odr1);
                    if (s1.Length > 21)
                        DeserializeSemiAutoPlanReserve(s1[21].Replace("\"", ""), ref odr1);

                    SemiAutoType odrSemi = new SemiAutoType();

                    int i = 23;
                    while (s1[i].Trim() != "pxList")
                    {
                        string[] s2 = s1[i].Split("/");

                        odrSemi.折弯序号 = (i - 22);
                        odrSemi.行动类型 = NormalizeSemiAutoActionType(Convert.ToInt32(s2[0]));
                        odrSemi.折弯方向 = Convert.ToInt32(s2[1]);
                        odrSemi.折弯角度 = Math.Round(Convert.ToSingle(s2[2]), 3);
                        odrSemi.回弹值 = Math.Round(Convert.ToSingle(s2[3]), 2);
                        odrSemi.后挡位置 = Math.Round(Convert.ToSingle(s2[4]), 2);
                        odrSemi.抓取类型 = Convert.ToInt32(s2[5]);
                        odrSemi.松开高度 = Convert.ToInt32(s2[6]);
                        odrSemi.翻板收缩值 = Convert.ToInt32(s2[7]);
                        odrSemi.重新抓取 = Convert.ToInt32(s2[8]);
                        ReadExtendedSemiAutoFields(s2, ref odrSemi);
                        odr1.lstSemiAuto.Add(odrSemi);
                        i++;
                    }
                    i++;
                    while (s1[i].Trim() != "LengthAngle")
                    {
                        string[] s2 = s1[i].Split("/");

                        odr1.pxList.Add(new Point(Convert.ToInt32(s2[0]), Convert.ToInt32(s2[1])));
                        i++;
                    }
                    i++;
                    int j = 0;
                    while (i < s1.Length - 1)
                    {
                        string[] s2 = s1[i].Split("/");

                        odr1.lengAngle[j].Length = Convert.ToDouble(s2[0]);
                        odr1.lengAngle[j].TaperWidth = Convert.ToDouble(s2[1]);
                        odr1.lengAngle[j].Angle = Convert.ToDouble(s2[2]);
                        if (s2.Length > 3 && int.TryParse(s2[3], out int squashMode))
                            odr1.lengAngle[j].挤压方式 = (SquashMode)squashMode;
                        i++; j++;
                    }
                    string[] s22 = s1[i].Split("/");
                    odr1.lengAngle[99].Length = Convert.ToDouble(s22[0]);
                    odr1.lengAngle[99].TaperWidth = Convert.ToDouble(s22[1]);
                    odr1.lengAngle[99].Angle = Convert.ToDouble(s22[2]);
                    if (s22.Length > 3 && int.TryParse(s22[3], out int tailSquashMode))
                        odr1.lengAngle[99].挤压方式 = (SquashMode)tailSquashMode;
                    BackfillLegacySemiAutoMetadata(ref odr1);

                    GblOrder.Add(odr1);
                }
            }
        }

        private void LoadParaFile(int sel)         //0:仅配置文件  1:配置文件+角度文件
        {
            if (File.Exists(path2))
            {
                string[] lines = System.IO.File.ReadAllLines(path2, Encoding.Default);
                int j = 0, k = 0;
                bool isStr = false;
                bool isPreviewCollisionConfig = false;
                //依次读取每行数据
                foreach (string s in lines)
                {
                    if (s == "[GlobalSwitch]")
                    { ConfigData[j++] = 9990; isStr = false; isPreviewCollisionConfig = false; }
                    else if (s == "[ClampHeight]")
                    { ConfigData[j++] = 9991; isStr = false; isPreviewCollisionConfig = false; }
                    else if (s == "[BackgaugeApron]")
                    { ConfigData[j++] = 9992; isStr = false; isPreviewCollisionConfig = false; }
                    else if (s == "[PresetLengths]")
                    { ConfigData[j++] = 9993; isStr = false; isPreviewCollisionConfig = false; }
                    else if (s == "[PresetAngles]")
                    { ConfigData[j++] = 9994; isStr = false; isPreviewCollisionConfig = false; }
                    else if (s == "[MachineSetup]")
                    { ConfigData[j++] = 9995; isStr = false; isPreviewCollisionConfig = false; }
                    else if (s == "[ManualOldSelect]")
                    { ConfigData[j++] = 9996; isStr = false; isPreviewCollisionConfig = false; }
                    else if (s == "[AutoFeedPara]")
                    { ConfigData[j++] = 9997; isStr = false; isPreviewCollisionConfig = false; }
                    else if (s == "[OtherConfig]")
                    { ConfigData[j++] = 9998; isStr = true; isPreviewCollisionConfig = false; }
                    else if (s == "[PreviewCollision]")
                    { isPreviewCollisionConfig = true; isStr = false; }
                    else if (isPreviewCollisionConfig)
                    { continue; }
                    else if (s.Trim() == "")
                    {
                        if (!isStr)
                            ConfigData[j++] = 9999;
                    }
                    else if (s.Length >= 5 && s.Substring(0, 5) == "-----")
                    { ConfigData[j++] = 9999; isStr = false; }
                    else
                    {
                        if (isStr)
                        {
                            string[] s1 = s.Split("#");
                            ConfigStr[k++] = s1[s1.Length - 1].Trim();
                        }
                        else
                        {
                            string[] s1 = s.Split(" ");
                            ConfigData[j++] = Convert.ToSingle(s1[s1.Length - 1]);
                        }
                    }
                }
            }
            LoadPreviewCollisionConfig(path2);
            if (sel == 0) return;

            LoadAngleAdditFile();
        }

        private static string ReadAngleAdditValue(string[] lines, int index, string key)
        {
            if (index < 0 || index >= lines.Length)
                return "";

            string line = lines[index].Trim();
            string prefix = key + "=";
            if (!line.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return "";

            return line.Substring(prefix.Length).Trim();
        }

        private static float ReadAngleAdditFloatValue(string line)
        {
            string[] parts = line.Split("=");
            if (parts.Length < 2)
                return 0;

            string text = parts[1].Trim();
            if (float.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out float currentValue))
                return currentValue;
            if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float invariantValue))
                return invariantValue;
            return 0;
        }

        private void LoadAngleAdditFile()
        {
            ClearAngleAdditCache();
            if (!File.Exists(path3))
                return;

            string[] lines = System.IO.File.ReadAllLines(path3, Encoding.Default);
            int idx = 0;
            for (int i = 0; i < lines.Length && idx < angleAddit.Length; i++)
            {
                string line = lines[i].Trim();
                if (!line.StartsWith("[", StringComparison.Ordinal))
                    continue;

                angleAddit[idx] = CreateEmptyAngleAddit(line);
                angleAddit[idx].Material = ReadAngleAdditValue(lines, i + 1, "Material");
                angleAddit[idx].Strength = ReadAngleAdditValue(lines, i + 2, "Strength");
                angleAddit[idx].Thickness = ReadAngleAdditValue(lines, i + 3, "Thickness");
                angleAddit[idx].MachingGauging = ReadAngleAdditValue(lines, i + 4, "MachineGauging");

                for (int j = 0; j < AngleAdditRangeCount && i + 5 + j < lines.Length; j++)
                    angleAddit[idx].AngleRange[j] = ReadAngleAdditFloatValue(lines[i + 5 + j]);

                idx++;
            }
        }

        private void LoadInitSet()
        {
            MainFrm.Hmi_bArray[0] = Convert.ToBoolean(ConfigData[L1_GlobalSwitch + 1]);
            MainFrm.Hmi_bArray[1] = Convert.ToBoolean(ConfigData[L1_GlobalSwitch + 2]);
            MainFrm.Hmi_bArray[2] = Convert.ToBoolean(ConfigData[L1_GlobalSwitch + 3]);
            MainFrm.Hmi_bArray[3] = Convert.ToBoolean(ConfigData[L1_GlobalSwitch + 6]);
            MainFrm.Hmi_bArray[4] = Convert.ToBoolean(ConfigData[L1_GlobalSwitch + 4]);
            MainFrm.Hmi_bArray[5] = Convert.ToBoolean(ConfigData[L1_GlobalSwitch + 7]);
            MainFrm.Hmi_bArray[6] = Convert.ToBoolean(ConfigData[L1_GlobalSwitch + 10]);
            MainFrm.Hmi_bArray[7] = Convert.ToBoolean(ConfigData[L1_GlobalSwitch + 5]);

            MainFrm.Hmi_rArray[100] = ConfigData[L2_ClampHeight + 1];
            MainFrm.Hmi_rArray[101] = ConfigData[L2_ClampHeight + 2];
            MainFrm.Hmi_rArray[102] = ConfigData[L2_ClampHeight + 3];
            MainFrm.Hmi_rArray[103] = ConfigData[L2_ClampHeight + 4];
            MainFrm.Hmi_rArray[104] = ConfigData[L2_ClampHeight + 5];
            MainFrm.Hmi_rArray[105] = ConfigData[L2_ClampHeight + 6];
            MainFrm.Hmi_rArray[106] = ConfigData[L2_ClampHeight + 7];

            MainFrm.Hmi_rArray[110] = ConfigData[L3_BackgaugeApron + 1];
            MainFrm.Hmi_rArray[111] = ConfigData[L3_BackgaugeApron + 2];
            MainFrm.Hmi_rArray[112] = ConfigData[L3_BackgaugeApron + 3];
            MainFrm.Hmi_rArray[113] = ConfigData[L3_BackgaugeApron + 4];
            MainFrm.Hmi_rArray[114] = ConfigData[L3_BackgaugeApron + 5];
            MainFrm.Hmi_rArray[115] = ConfigData[L3_BackgaugeApron + 6];
            MainFrm.Hmi_rArray[116] = ConfigData[L3_BackgaugeApron + 7];
            MainFrm.Hmi_rArray[117] = ConfigData[L3_BackgaugeApron + 8];
            MainFrm.Hmi_rArray[118] = ConfigData[L3_BackgaugeApron + 9];
            MainFrm.Hmi_rArray[119] = ConfigData[L3_BackgaugeApron + 10];
            MainFrm.Hmi_rArray[120] = ConfigData[L3_BackgaugeApron + 11];
            MainFrm.Hmi_rArray[121] = ConfigData[L3_BackgaugeApron + 12];
            MainFrm.Hmi_rArray[122] = ConfigData[L3_BackgaugeApron + 13];
            MainFrm.Hmi_rArray[123] = ConfigData[L3_BackgaugeApron + 14];
            MainFrm.Hmi_rArray[95] = ConfigData[L8_AutoFeedPara + 5];
            MainFrm.Hmi_rArray[96] = ConfigData[L8_AutoFeedPara + 6];
            MainFrm.Hmi_rArray[97] = ConfigData[L8_AutoFeedPara + 7];
            MainFrm.Hmi_rArray[98] = ConfigData[L8_AutoFeedPara + 8];
            MainFrm.Hmi_rArray[99] = ConfigData[L8_AutoFeedPara + 9];
            MainFrm.Hmi_rArray[124] = ConfigData[L3_BackgaugeApron + 15];
            MainFrm.Hmi_rArray[125] = ConfigData[L3_BackgaugeApron + 16];
            MainFrm.Hmi_rArray[126] = ConfigData[L3_BackgaugeApron + 17];
            MainFrm.Hmi_rArray[127] = ConfigData[L3_BackgaugeApron + 18];
            MainFrm.Hmi_rArray[128] = ConfigData[L3_BackgaugeApron + 19];
            MainFrm.Hmi_rArray[129] = ConfigData[L6_MachineSetup + 8];

            MainFrm.Hmi_rArray[FeedOffsetHmiRealIndex] = ConfigData[L8_AutoFeedPara + 1];
            MainFrm.Hmi_rArray[SetMoveFeedHmiRealIndex] = ConfigData[L8_AutoFeedPara + 2];
            MainFrm.Hmi_rArray[ClampFeedPositionHmiRealIndex] = ConfigData[L8_AutoFeedPara + 3];
            MainFrm.Hmi_rArray[FeedPositionHmiRealIndex] = ConfigData[L8_AutoFeedPara + 4];

            float releasePositionOffset = ConfigData[L8_AutoFeedPara + ReleasePositionOffsetConfigOffset];
            if (releasePositionOffset == 9999.0F)
                releasePositionOffset = DefaultReleasePositionOffset;
            MainFrm.Hmi_rArray[ReleasePositionOffsetHmiRealIndex] = releasePositionOffset;

            MainFrm.Hmi_bArray[45] = Convert.ToBoolean(ConfigData[MainFrm.L7_ManualOldSelect + 1]);
            MainFrm.Hmi_bArray[46] = Convert.ToBoolean(ConfigData[MainFrm.L7_ManualOldSelect + 2]);

            MainFrm.Hmi_rArray[50] = ConfigData[MainFrm.L7_ManualOldSelect + 3];
            MainFrm.Hmi_rArray[51] = ConfigData[MainFrm.L7_ManualOldSelect + 4];
            MainFrm.Hmi_rArray[52] = ConfigData[MainFrm.L7_ManualOldSelect + 5];
            MainFrm.Hmi_rArray[53] = ConfigData[MainFrm.L7_ManualOldSelect + 6];
            MainFrm.Hmi_rArray[54] = ConfigData[MainFrm.L7_ManualOldSelect + 7];
            MainFrm.Hmi_rArray[55] = ConfigData[MainFrm.L7_ManualOldSelect + 8];
            MainFrm.Hmi_rArray[56] = ConfigData[MainFrm.L7_ManualOldSelect + 9];

            MainFrm.SpringTop = MainFrm.ConfigData[MainFrm.L7_ManualOldSelect + 10];
            MainFrm.SpringBtm = MainFrm.ConfigData[MainFrm.L7_ManualOldSelect + 11];

            int angleAdditId = Math.Clamp(Convert.ToInt32(MainFrm.Hmi_rArray[56]), 0, Math.Max(0, GetAngleAdditCount() - 1));
            ApplyAngleAdditToHmiArrays(angleAdditId);


            pnlMT5.Visible = pnlMT6.Visible = pnlMT7.Visible = pnlMT8.Visible =
            lbMT5.Visible = lbMT6.Visible = lbMT7.Visible = lbMT8.Visible = (ConfigData[L1_GlobalSwitch + 9] > 400);
            pnlMT9.Visible = lbMT9.Visible = (ConfigData[L1_GlobalSwitch + 9] > 800);
        }

        public void wrtOrderList(string name)
        {
            //if (File.Exists(path1))
            //{
            //    string[] lines = System.IO.File.ReadAllLines(path1);
            //    int idx = 0;

            //    while (lines[idx].Trim() != name)
            //    { idx++; }

            //    File.WriteAllLines(path1, lines);
            //}
        }


        public void RefreshAngleAdditMaterialList(int selectedIndex)
        {
            int count = GetAngleAdditCount();
            cbx材料选择.SelectedIndexChanged -= cbx材料选择_SelectedIndexChanged;
            cbx材料选择.Items.Clear();
            for (int i = 0; i < count; i++)
                cbx材料选择.Items.Add(angleAddit[i].Type);

            if (count > 0)
                cbx材料选择.SelectedIndex = Math.Clamp(selectedIndex, 0, count - 1);
            else
                cbx材料选择.SelectedIndex = -1;

            cbx材料选择.SelectedIndexChanged += cbx材料选择_SelectedIndexChanged;
        }

        private static string FormatAngleAdditFloat(float value)
        {
            return value.ToString("G9", CultureInfo.InvariantCulture);
        }

        //每组35行: 名字1行+参数4行+角度15行+角2度15行.
        public void wrtAngleAdditFile(string type)
        {
            List<string> lines = new List<string>();
            int count = GetAngleAdditCount();
            for (int idx = 0; idx < count; idx++)
            {
                EnsureAngleAdditItem(idx);
                lines.Add(angleAddit[idx].Type);
                lines.Add("Material=" + angleAddit[idx].Material);
                lines.Add("Strength=" + angleAddit[idx].Strength);
                lines.Add("Thickness=" + angleAddit[idx].Thickness);
                lines.Add("MachineGauging=" + angleAddit[idx].MachingGauging);

                for (int j = 0; j < AngleAdditRangeCount; j++)
                {
                    string key = j < AngleAdditVisibleRows
                        ? "AngleRange" + Convert.ToString((j + 1) * 10)
                        : "Angle2Range" + Convert.ToString((j - AngleAdditVisibleRows + 1) * 10);
                    lines.Add(key + "=" + FormatAngleAdditFloat(angleAddit[idx].AngleRange[j]));
                }
            }

            string? directory = Path.GetDirectoryName(path3);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
            File.WriteAllLines(path3, lines, Encoding.Default);
        }

        //分类名字+分类下的行号,两个标志写入,0:所有行都写入
        public void wrtConfigFile(string type, int line)
        {
            if (File.Exists(path2))
            {
                string[] lines = System.IO.File.ReadAllLines(path2);
                int idx = 0;
                int start = 0;
                int end;
                if (line > 0)
                { start = end = line; }
                else
                { start = 0; end = 99; }


                while (lines[idx].Trim() != type)
                { idx++; }
                if (type == "[GlobalSwitch]")
                {
                    while (start <= end && lines[idx + start].Trim() != "")
                    {
                        string[] s1 = lines[idx + start].Split(" ");
                        string str = lines[idx + start].Substring(0, lines[idx + start].Length - s1[s1.Length - 1].Length);
                        lines[idx + start] = str + string.Format("{0:F2}", ConfigData[idx + start]);
                        start++;
                    }
                }
                else if (type == "[ClampHeight]" || type == "[BackgaugeApron]" || type == "[PresetLengths]" || type == "[PresetAngles]" || type == "[MachineSetup]" || type == "[ManualOldSelect]" || type == "[AutoFeedPara]")
                {
                    if (type == "[MachineSetup]" && line == DefaultSemiAutoGripConfigOffset)
                    {
                        EnsureConfigLineBeforeSectionSeparator(
                            ref lines,
                            idx,
                            line,
                            "DefaultGripType",
                            ConfigData[idx + line]);
                    }
                    else if (type == "[AutoFeedPara]" && line == ReleasePositionOffsetConfigOffset)
                    {
                        EnsureConfigLineBeforeSectionSeparator(
                            ref lines,
                            idx,
                            line,
                            "ReleasePositionOffset",
                            ConfigData[L8_AutoFeedPara + ReleasePositionOffsetConfigOffset]);
                    }

                    while (start <= end && lines[idx + start].Substring(0, 5) != "-----")
                    {
                        string[] s1 = lines[idx + start].Split(" ");
                        if (start != 0)
                        {
                            string str = lines[idx + start].Substring(0, lines[idx + start].Length - s1[s1.Length - 1].Length);
                            lines[idx + start] = str + string.Format("{0:F2}", ConfigData[idx + start]);
                        }
                        start++;
                    }
                    idx++;
                }
                else if (type == "[OtherConfig]")
                {
                    while (start <= end && lines[idx + start].Substring(0, 5) != "-----")
                    {
                        string[] s1 = lines[idx + start].Split("#");
                        if (start != 0)
                        {
                            lines[idx + start] = s1[0].Trim() + " # " + ConfigStr[start - 1];
                        }

                        start++;
                    }
                }
                File.WriteAllLines(path2, lines);
            }
        }

        private static void EnsureConfigLineBeforeSectionSeparator(
            ref string[] lines,
            int sectionIndex,
            int line,
            string key,
            float defaultValue)
        {
            int separatorIndex = sectionIndex + 1;
            while (separatorIndex < lines.Length && !lines[separatorIndex].StartsWith("-----", StringComparison.Ordinal))
                separatorIndex++;

            int targetIndex = sectionIndex + line;
            if (targetIndex < separatorIndex)
                return;

            List<string> updatedLines = new List<string>(lines);
            while (separatorIndex <= targetIndex)
            {
                string currentKey = separatorIndex == targetIndex
                    ? key
                    : "Reserved" + (separatorIndex - sectionIndex).ToString("D2");
                updatedLines.Insert(separatorIndex, currentKey + " " + string.Format("{0:F2}", defaultValue));
                separatorIndex++;
            }

            lines = updatedLines.ToArray();
        }

        private string Generate1Order(string name, IReadOnlyList<SemiAutoType>? stepsOverride = null)
        {
            CurtOrder.Name = name;
            IReadOnlyList<SemiAutoType> steps = stepsOverride ?? CurtOrder.lstSemiAuto;
            string str = "Name:\"" + CurtOrder.Name + "\",";
            str += " Width:" + CurtOrder.Width.ToString() + ",";
            str += " SheetLength:" + CurtOrder.SheetLength.ToString() + ",";
            str += " Thickness:" + CurtOrder.Thickness.ToString() + ",";
            str += " MaterialName:\"" + CurtOrder.MaterialName.ToString() + "\",";
            str += " Customer:\"" + CurtOrder.Customer.ToString() + "\",";
            str += " Remark:\"" + CurtOrder.Remark + "\",";
            str += " isTaper:\"" + CurtOrder.isTaper + "\",";
            str += " TaperLength:" + CurtOrder.TaperLength + ",";
            str += " Reserve3:\"" + SerializeInlineSlitReserve(CurtOrder) + "\",";
            str += " Reserve4:\"" + SerializeSemiAutoPlanReserve(CurtOrder) + "\",";
            str += " SemiAutoList:";
            for (int i = 0; i < steps.Count; i++)
            {
                str += steps[i].行动类型.ToString() + "/" + steps[i].折弯方向.ToString() + "/" + steps[i].折弯角度.ToString() + "/";
                str += steps[i].回弹值.ToString() + "/" + steps[i].后挡位置.ToString() + "/" + steps[i].抓取类型.ToString() + "/";
                str += steps[i].松开高度.ToString() + "/" + steps[i].翻板收缩值.ToString() + "/" + steps[i].重新抓取.ToString() + "/";
                str += steps[i].长角序号.ToString() + "/" + steps[i].坐标序号.ToString() + "/" + steps[i].内外选择.ToString() + "/";
                str += (steps[i].is色下 ? "1" : "0") + "/" + steps[i].操作提示.ToString() + "/" + steps[i].锥度斜率.ToString(CultureInfo.InvariantCulture) + "/";
                str += ((int)steps[i].挤压方式).ToString(CultureInfo.InvariantCulture) + ",";
            }
            str += " pxList:";
            for (int i = 0; i < CurtOrder.pxList.Count; i++)
            {
                str += CurtOrder.pxList[i].X.ToString() + "/" + CurtOrder.pxList[i].Y.ToString() + ",";
            }
            str += "LengthAngle:";
            str += CurtOrder.lengAngle[0].Length.ToString() + "/" + CurtOrder.lengAngle[0].TaperWidth.ToString() + "/" + CurtOrder.lengAngle[0].Angle.ToString() + "/" + ((int)CurtOrder.lengAngle[0].挤压方式).ToString() + ",";
            int j = 1;
            while (CurtOrder.lengAngle[j].Angle > 0 || CurtOrder.lengAngle[j].Length > 0)
            {
                str += CurtOrder.lengAngle[j].Length.ToString() + "/" + CurtOrder.lengAngle[j].TaperWidth.ToString() + "/" + CurtOrder.lengAngle[j].Angle.ToString() + "/" + ((int)CurtOrder.lengAngle[j].挤压方式).ToString() + ",";
                j++;
            }
            str += CurtOrder.lengAngle[99].Length.ToString() + "/" + CurtOrder.lengAngle[99].TaperWidth.ToString() + "/" + CurtOrder.lengAngle[99].Angle.ToString() + "/" + ((int)CurtOrder.lengAngle[99].挤压方式).ToString() + ",";

            return str;
        }

        private IReadOnlyList<SemiAutoType>? GetCurrentManualStepsForExport()
        {
            if (subOPManual != null && subOPManual.HasGridSteps())
            {
                subOPManual.ApplyGridSnapshotToOrder();
                return new List<SemiAutoType>(CurtOrder.lstSemiAuto);
            }

            return null;
        }
        private void button2_Click_1(object sender, EventArgs e)
        {
            //wrtAngleMap("[bense0.6]");
            wrtConfigFile("[ClampHeight]", 3);
        }
        private void adsClient_AdsNotificationEx(object sender, AdsNotificationExEventArgs e)
        {
            //TextBox textBox = (TextBox)e.UserData;
            Type type = e.Value.GetType();
            int NotiHandle = e.NotificationHandle;
            if (type == typeof(string) || type.IsPrimitive)
            {
                return;
            }
            else if (type == typeof(bool[]))
            {
                Hmi_bArray = (bool[])e.Value;
            }
            else if (type == typeof(Int16[]) && NotiHandle == 2)     //1.Hmi_bArray  2.Hmi_iArray    3.Hmi_rArray    4.Hmi_iSemiAuto 5.Hmi_iAuto 6.Hmi_iSlitter
            {
                Hmi_iArray = (Int16[])e.Value;
            }
            else if (type == typeof(Int16[]) && NotiHandle == 4)
            {
                Hmi_iSemiAuto = (Int16[])e.Value;
            }
            else if (type == typeof(Int16[]) && NotiHandle == 5)
            {
                Hmi_iAuto = (Int16[])e.Value;
            }

            else if (type == typeof(Int16[]) && NotiHandle == 7)
            {
                Hmi_iAngleMapTop = (Int16[])e.Value;
            }
            else if (type == typeof(Int16[]) && NotiHandle == 8)
            {
                Hmi_iAngleMapBtm = (Int16[])e.Value;
            }
            else if (type == typeof(Int16[]) && NotiHandle == 9)
            {
                Hmi_iHeightMap = (Int16[])e.Value;
            }
            //else if (type == typeof(float[]))
            //{
            //    Hmi_rArray = (float[])e.Value;
            //}
            else if (type == typeof(float[]) && NotiHandle == 3)
            {
                Hmi_rArray = (float[])e.Value;
            }


        }
        private void AdsConnect()
        {
            if (LegacyAdsConnectDisabled)
            {
                return;
            }

            //ADS
            adsClient = new TcAdsClient();
            notificationHandles = new ArrayList();
            byte[] netidva = new byte[6];

            netidva[0] = 192;
            netidva[1] = 168;
            netidva[2] = 78;
            netidva[3] = 10;

            netidva[4] = 1;
            netidva[5] = 1;
            AmsNetId netid = new AmsNetId(netidva);
            adsClient.AdsNotificationEx += new AdsNotificationExEventHandler(adsClient_AdsNotificationEx);
            try
            {
                adsClient.Connect(netid, 851);

                H_bArray = adsClient.CreateVariableHandle("GVL.Hmi_bArray");     //必须要加"."
                H_iArray = adsClient.CreateVariableHandle("GVL.Hmi_iArray");
                H_rArray = adsClient.CreateVariableHandle("GVL.Hmi_rArray");
                H_iSemiAuto = adsClient.CreateVariableHandle("GVL.Hmi_iSemiAuto");
                H_iAuto = adsClient.CreateVariableHandle("GVL.Hmi_iAuto");
                H_rSlitter = adsClient.CreateVariableHandle("GVL.Hmi_rSlitter");
                H_iAngleMapTop = adsClient.CreateVariableHandle("GVL.AngleMap_Top");
                H_iAngleMapBtm = adsClient.CreateVariableHandle("GVL.AngleMap_Btm");
                H_iHeightMap = adsClient.CreateVariableHandle("GVL.HeightMap");
                H_rAdvPara = adsClient.CreateVariableHandle("GVL.AdvPara");
                AdsConn = true;
                TryConnectSemiAutoExtensionProtocol();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
                AdsConn = false;
            }
        }

        public void AdsNotificationEn()
        {
            if (notificationHandles.Count > 0)
            {
                return;
            }

            try
            {
                //register notification
                notificationHandles.Add(adsClient.AddDeviceNotificationEx("GVL.Hmi_bArray", AdsTransMode.OnChange, 300, 0, Hmi_bArray, typeof(Boolean[]), new int[] { 300 }));
                notificationHandles.Add(adsClient.AddDeviceNotificationEx("GVL.Hmi_iArray", AdsTransMode.OnChange, 330, 0, Hmi_iArray, typeof(Int16[]), new int[] { 300 }));
                notificationHandles.Add(adsClient.AddDeviceNotificationEx("GVL.Hmi_rArray", AdsTransMode.OnChange, 370, 0, Hmi_rArray, typeof(float[]), new int[] { 300 }));
                notificationHandles.Add(adsClient.AddDeviceNotificationEx("GVL.Hmi_iSemiAuto", AdsTransMode.OnChange, 1000, 0, Hmi_iSemiAuto, typeof(Int16[]), new int[] { 1000 }));
                notificationHandles.Add(adsClient.AddDeviceNotificationEx("GVL.Hmi_iAuto", AdsTransMode.OnChange, 1000, 0, Hmi_iAuto, typeof(Int16[]), new int[] { 300 }));
                notificationHandles.Add(adsClient.AddDeviceNotificationEx("GVL.Hmi_rSlitter", AdsTransMode.OnChange, 1000, 0, Hmi_rSlitter, typeof(float[]), new int[] { 30 }));
                notificationHandles.Add(adsClient.AddDeviceNotificationEx("GVL.AngleMap_Top", AdsTransMode.OnChange, 1099, 0, Hmi_iAngleMapTop, typeof(Int16[]), new int[] { 200 }));
                notificationHandles.Add(adsClient.AddDeviceNotificationEx("GVL.AngleMap_Btm", AdsTransMode.OnChange, 1099, 0, Hmi_iAngleMapBtm, typeof(Int16[]), new int[] { 200 }));
                notificationHandles.Add(adsClient.AddDeviceNotificationEx("GVL.HeightMap", AdsTransMode.OnChange, 1099, 0, Hmi_iHeightMap, typeof(Int16[]), new int[] { 400 }));
                notificationHandles.Add(adsClient.AddDeviceNotificationEx("GVL.AdvPara", AdsTransMode.OnChange, 1000, 0, Hmi_rAdvPara, typeof(float[]), new int[] { 100 }));
            }
            catch (Exception ex)
            {
                List<string> cleanupErrors = new List<string>();
                foreach (int handle in notificationHandles)
                {
                    try
                    {
                        adsClient.DeleteDeviceNotification(handle);
                    }
                    catch (Exception cleanupEx)
                    {
                        cleanupErrors.Add(cleanupEx.Message);
                    }
                }

                notificationHandles.Clear();
                string message = ex.Message;
                if (cleanupErrors.Count > 0)
                {
                    message += Environment.NewLine + string.Join(Environment.NewLine, cleanupErrors);
                }

                MessageBox.Show(message);
            }
        }
        public void AdsWritePlc()
        {
            if (AdsConn)       //连接上时才通信,免得在测试时总是出现提示框
            {
                try
                {
                    adsClient.WriteAny(H_bArray, Hmi_bArray);
                    adsClient.WriteAny(H_iArray, Hmi_iArray);
                    adsClient.WriteAny(H_rArray, Hmi_rArray);
                    adsClient.WriteAny(H_iSemiAuto, Hmi_iSemiAuto);
                    adsClient.WriteAny(H_iAuto, Hmi_iAuto);
                    adsClient.WriteAny(H_rSlitter, Hmi_rSlitter);
                    adsClient.WriteAny(H_iAngleMapTop, Hmi_iAngleMapTop);
                    adsClient.WriteAny(H_iAngleMapBtm, Hmi_iAngleMapBtm);
                    adsClient.WriteAny(H_iHeightMap, Hmi_iHeightMap);

                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message);
                }
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {

            AdsWritePlc1float(30, (float)23.78);
        }
        public void AdsWritePlc1Bit(int addr, bool b1)
        {
            if (AdsConn)       //连接上时才通信,免得在测试时总是出现提示框
            {
                try
                {
                    int H_handle = adsClient.CreateVariableHandle("GVL.Hmi_bArray[" + addr.ToString() + "]");
                    adsClient.WriteAny(H_handle, b1);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message);
                }
            }
        }
        public void AdsWritePlc1Int(int addr, Int16 int1)
        {
            if (AdsConn)       //连接上时才通信,免得在测试时总是出现提示框
            {
                try
                {
                    int H_handle = adsClient.CreateVariableHandle("GVL.Hmi_iArray[" + addr.ToString() + "]");
                    adsClient.WriteAny(H_handle, int1);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message);
                }
            }
        }
        public void AdsWritePlc1float(int addr, float flt1)
        {
            if (AdsConn)       //连接上时才通信,免得在测试时总是出现提示框
            {
                try
                {
                    int H_handle = adsClient.CreateVariableHandle("GVL.Hmi_rArray[" + addr.ToString() + "]");
                    adsClient.WriteAny(H_handle, flt1);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message);
                }
            }
        }
        public void AdsWritePlcFloat()
        {
            if (AdsConn)       //连接上时才通信,免得在测试时总是出现提示框
            {
                try
                {
                    adsClient.WriteAny(H_rArray, Hmi_rArray);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message);
                }
            }
        }
        public void AdsWritePlc_SemiAuto()
        {
            if (AdsConn)       //连接上时才通信,免得在测试时总是出现提示框
            {
                try
                {
                    adsClient.WriteAny(H_iSemiAuto, Hmi_iSemiAuto);
                    if (H_iSemiAutoExt != 0)
                        adsClient.WriteAny(H_iSemiAutoExt, Hmi_iSemiAutoExt);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message);
                }
            }
        }

        private void TryConnectSemiAutoExtensionProtocol()
        {
            H_iSemiAutoExt = 0;
            H_iSemiAutoExtStatus = 0;
            Array.Clear(Plc_iSemiAutoExtStatus, 0, Plc_iSemiAutoExtStatus.Length);

            try
            {
                H_iSemiAutoExt = adsClient.CreateVariableHandle("GVL.Hmi_iSemiAutoExt");
                H_iSemiAutoExtStatus = adsClient.CreateVariableHandle("GVL.Plc_iSemiAutoExtStatus");
                RefreshSemiAutoExtensionProtocolStatus();
            }
            catch
            {
                // 扩展协议是可选能力。旧 PLC 缺少符号时保留基础十字段通信，
                // 生产下发边界会明确拒绝需要该能力的中间挤压。
                H_iSemiAutoExt = 0;
                H_iSemiAutoExtStatus = 0;
                Array.Clear(Plc_iSemiAutoExtStatus, 0, Plc_iSemiAutoExtStatus.Length);
            }
        }

        private void RefreshSemiAutoExtensionProtocolStatus()
        {
            if (!AdsConn || H_iSemiAutoExtStatus == 0)
                return;

            try
            {
                Plc_iSemiAutoExtStatus = (short[])adsClient.ReadAny(
                    H_iSemiAutoExtStatus,
                    typeof(short[]),
                    new[] { SemiAutoProtocolStatusLength });
            }
            catch
            {
                Array.Clear(Plc_iSemiAutoExtStatus, 0, Plc_iSemiAutoExtStatus.Length);
            }
        }
        public void AdsWritePlc_AngleMap()
        {
            if (AdsConn)       //连接上时才通信,免得在测试时总是出现提示框
            {
                try
                {
                    adsClient.WriteAny(H_iAngleMapTop, Hmi_iAngleMapTop);
                    adsClient.WriteAny(H_iAngleMapBtm, Hmi_iAngleMapBtm);
                    adsClient.WriteAny(H_iHeightMap, Hmi_iHeightMap);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message);
                }
            }
        }
        public void AdsWritePlc_AdvPara()
        {
            if (AdsConn)       //连接上时才通信,免得在测试时总是出现提示框
            {
                try
                {
                    adsClient.WriteAny(H_rAdvPara, Hmi_rAdvPara);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message);
                }
            }
        }

        public void AdsWritePlc1AdvPara(int addr, float value)
        {
            if (AdsConn)
            {
                try
                {
                    int handle = adsClient.CreateVariableHandle("GVL.AdvPara[" + addr.ToString() + "]");
                    adsClient.WriteAny(handle, value);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message);
                }
            }
        }

        private void lbAdsConn_Click(object sender, EventArgs e)
        {
            AdsConnEx();
        }
        void AdsConnEx()
        {
            //return;
            if (!AdsConn)
                AdsConnect();
            if (AdsConn)
            {
                //MessageBox.Show("Connect PLC Successful!", "CONNECT", MessageBoxButtons.OK);
                lbAdsConn.BackColor = Color.Green;
                AdsNotificationEn();
            }
            else
                lbAdsConn.BackColor = Color.Red;
        }

        private void lbExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }
        private void sw单工双工_Click(object sender, EventArgs e)
        {
            MainFrm.Hmi_bArray[0] = !MainFrm.Hmi_bArray[0];
            sw单工双工.BackgroundImage = MainFrm.Hmi_bArray[0] ? global::JSZW1000A.Properties.Resources.btm_单工双工1 : global::JSZW1000A.Properties.Resources.btm_单工双工0;

            AdsWritePlc1Bit(0, MainFrm.Hmi_bArray[0]);

            MainFrm.ConfigData[MainFrm.L1_GlobalSwitch + 1] = Convert.ToSingle(MainFrm.Hmi_bArray[0]);
            wrtConfigFile("[GlobalSwitch]", 1);
        }
        private void pnl双工_Click(object sender, EventArgs e)
        {
            MainFrm.Hmi_bArray[0] = true;
            AdsWritePlc1Bit(0, MainFrm.Hmi_bArray[0]);

            MainFrm.ConfigData[MainFrm.L1_GlobalSwitch + 1] = Convert.ToSingle(MainFrm.Hmi_bArray[0]);
            wrtConfigFile("[GlobalSwitch]", 1);
        }

        private void pnl单工_Click(object sender, EventArgs e)
        {
            MainFrm.Hmi_bArray[0] = false;
            AdsWritePlc1Bit(0, MainFrm.Hmi_bArray[0]);

            MainFrm.ConfigData[MainFrm.L1_GlobalSwitch + 1] = Convert.ToSingle(MainFrm.Hmi_bArray[0]);
            wrtConfigFile("[GlobalSwitch]", 1);
        }

        private void sw轻型重型_Click(object sender, EventArgs e)
        {
            TrySwitchWeightMode(!MainFrm.Hmi_bArray[1]);
        }

        private void TrySwitchWeightMode(bool lightMode)
        {
            if (MainFrm.Hmi_bArray[1] == lightMode)
                return;

            string s0 = lightMode
                ? Strings.Get("MainFrm.SwitchLightConfirm")
                : Strings.Get("MainFrm.SwitchHeavyConfirm");
            DialogAsk dlgTips = new DialogAsk("", s0);
            dlgTips.StartPosition = FormStartPosition.Manual;
            dlgTips.Location = new Point(500, 200);

            if (dlgTips.ShowDialog() == DialogResult.OK)
            {
                MainFrm.Hmi_bArray[1] = lightMode;
                sw轻型重型.BackgroundImage = MainFrm.Hmi_bArray[1] ? global::JSZW1000A.Properties.Resources.btm_轻重型1 : global::JSZW1000A.Properties.Resources.btm_轻重型0;
                AdsWritePlc1Bit(1, MainFrm.Hmi_bArray[1]);

                MainFrm.ConfigData[MainFrm.L1_GlobalSwitch + 2] = Convert.ToSingle(MainFrm.Hmi_bArray[1]);
                wrtConfigFile("[GlobalSwitch]", 2);
            }
        }

        private void pnl轻型_Click(object sender, EventArgs e)
        {
            TrySwitchWeightMode(true);
        }

        private void pnl重型_Click(object sender, EventArgs e)
        {
            TrySwitchWeightMode(false);
        }

        private void btn构图完成_Click(object sender, EventArgs e)
        {
            if (subOPAutoDraw == null)
                return;

            bool isSuccess = subOPAutoDraw.ExecuteCalculation();
            if (!isSuccess)
                return;

            MainFrm.Hmi_iArray[0] = 3;
            AdsWritePlc1Int(0, MainFrm.Hmi_iArray[0]);

            切入自动1(false, true);
        }

        private void ShowAutoSubWindow(Control subWindow)
        {
            ShowSubWindow(subWindow);
        }

        private void ShowSubWindow(Control subWindow)
        {
            Control[] previousControls = new Control[gpbSubWin.Controls.Count];
            gpbSubWin.Controls.CopyTo(previousControls, 0);

            gpbSubWin.SuspendLayout();
            try
            {
                gpbSubWin.Controls.Clear();
                gpbSubWin.Controls.Add(subWindow);
            }
            finally
            {
                gpbSubWin.ResumeLayout();
            }

            foreach (Control previousControl in previousControls)
            {
                if (!ReferenceEquals(previousControl, subWindow))
                {
                    ClearSubWindowReference(previousControl);
                    previousControl.Dispose();
                }
            }
        }

        private void ClearSubWindowReference(Control subWindow)
        {
            if (ReferenceEquals(subWindow, subOPManual))
                subOPManual = null!;
            if (ReferenceEquals(subWindow, subOPSetting))
                subOPSetting = null!;
            if (ReferenceEquals(subWindow, subOPSlitter))
                subOPSlitter = null!;
            if (ReferenceEquals(subWindow, subOPLibrary))
                subOPLibrary = null!;
            if (ReferenceEquals(subWindow, subOPAutoSet))
                subOPAutoSet = null!;
            if (ReferenceEquals(subWindow, subOPAuto1))
                subOPAuto1 = null!;
            if (ReferenceEquals(subWindow, subOPAutoDraw))
                subOPAutoDraw = null!;
            if (ReferenceEquals(subWindow, subOPAutoView))
                subOPAutoView = null!;
            if (ReferenceEquals(subWindow, SubCheckItem))
                SubCheckItem = null!;
        }

        private void HighlightAutoNavigation()
        {
            btn导航_自动.ForeColor = Color.FromArgb(96, 176, 255);
            btn导航_手动.ForeColor = btn导航_库.ForeColor = btn导航_设置.ForeColor = btn导航_分条.ForeColor = Color.White;
        }

        private void SelectAutoWorksheet(int index)
        {
            if (index == AutoWorksheetSetup)
                currentSemiAutoSendSource = SemiAutoSendSource.EngineeringSetup;
            else if (index == AutoWorksheetPreview || index == AutoWorksheetProduction)
                currentSemiAutoSendSource = SemiAutoSendSource.FoldPreview;
            db自动工作单选 = index;
            工作单显示();
        }

        private void SetFoldPreviewEntryButton(bool visible, string text, object? image, string? mode)
        {
            btn折弯预览.Visible = visible;
            if (visible)
            {
                btn折弯预览.Text = text;
                btn折弯预览.Image = (Image?)image;
            }

            btn折弯预览.Tag = mode;
        }

        private void ConfigureAuto1ActionButtons()
        {
            SetFoldPreviewEntryButton(true, Strings.Get("MainFrm.Action.FoldPreview"), global::JSZW1000A.Properties.Resources._123, FoldPreviewButtonModePreview);
            btn三维.Text = Strings.Get("MainFrm.Action.Workpiece3D");
            btn旋转.Text = Strings.Get("MainFrm.Action.Rotate");
            btn颜色侧翻.Text = Strings.Get("MainFrm.Action.ColorSideFlip");
            btn旋转.Image = global::JSZW1000A.Properties.Resources.Undo;
            btn颜色侧翻.Image = global::JSZW1000A.Properties.Resources.ReverseColours1;
            btn重置视图.Visible = btn三维.Visible = btn发送到半自动.Visible = btn旋转.Visible = btn颜色侧翻.Visible = true;
            btn构图完成.Visible = btn手动强制.Visible = btnFeed.Visible = btnOutFeed.Visible = false;
        }

        private void ConfigureAutoDrawActionButtons()
        {
            btn折弯预览.Visible = btn重置视图.Visible = btn三维.Visible = btn发送到半自动.Visible = btn旋转.Visible = btn颜色侧翻.Visible = false;
            btn构图完成.Visible = true;
        }

        private void ConfigureFoldPreviewActionButtons(bool previewMode)
        {
            currentSemiAutoSendSource = previewMode
                ? SemiAutoSendSource.FoldPreview
                : SemiAutoSendSource.FoldLayout;
            btn三维.Visible = btn旋转.Visible = btn颜色侧翻.Visible = false;
            btn构图完成.Visible = false;

            if (previewMode)
            {
                btn重置视图.Visible = true;
                btn发送到半自动.Visible = true;
                btn保存.Visible = true;
                btn另存为.Visible = true;
                SetFoldPreviewEntryButton(true, Strings.Get("MainFrm.FoldPreview.Layout"), global::JSZW1000A.Properties.Resources._123, FoldPreviewButtonModeLayout);
                return;
            }

            btn重置视图.Visible = false;
            btn发送到半自动.Visible = false;
            btn保存.Visible = false;
            btn另存为.Visible = false;
            SetFoldPreviewEntryButton(true, Strings.Get("MainFrm.Action.FoldPreview"), global::JSZW1000A.Properties.Resources._123, FoldPreviewButtonModePreview);
        }

        private void PrepareSemiAutoPlanForFoldPreview()
        {
            if (HasManualSemiAutoEdits())
            {
                NormalizeGeneratedSemiAutoSequence();
                CurtOrder.生产序列已生成 = true;
                return;
            }

            if (CurtOrder.lstSemiAuto.Count > 0 && HasValidSemiAutoGeometryData())
            {
                MarkLoadedFormalPlan();
                CurtOrder.生产序列已生成 = true;
                return;
            }

            if (!CurtOrder.生产序列已生成)
            {
                create生产序列(showFailureMessage: false);
                CurtOrder.生产序列已生成 = true;
            }
        }
        public void 切入自动1(bool isCal, bool 需生成序列)     //是否计算长度角度
        {
            CurtOrder.生产序列已生成 = !需生成序列;

            subOPAuto1 = new SubWindows.SubOPAuto(this, isCal);
            subOPAuto1.Show();
            ShowAutoSubWindow(subOPAuto1);
            Change锥度设定(CurtOrder.isTaper);
            SelectAutoWorksheet(AutoWorksheetSetup);
            pnl锥度设定.Visible = pnl自动4视图.Visible = pnl角度尺寸.Visible = true;
            txb锥度长度.Visible = lb锥度单位.Visible = false;
            ConfigureAuto1ActionButtons();
            HighlightAutoNavigation();
        }

        public void 切入自动绘图()
        {
            subOPAutoDraw = new SubWindows.SubOPAutoDraw(this);
            subOPAutoDraw.Show();
            ShowAutoSubWindow(subOPAutoDraw);
            SelectAutoWorksheet(AutoWorksheetQuickDraw);
            pnl锥度设定.Visible = pnl角度尺寸.Visible = false;
            pnl自动4视图.Visible = true;
            ConfigureAutoDrawActionButtons();
            HighlightAutoNavigation();
        }

        public double db工作单子项 = 0;
        private void lb工作单_角度尺寸_Click(object sender, EventArgs e)
        {
            Label btn = (Label)sender;
            if (btn.Name == "lb工作单_角度尺寸") { db工作单子项 = 0; }
            else if (btn.Name == "lb工作单_尺寸") { db工作单子项 = 1; }
            else if (btn.Name == "lb工作单_角度") { db工作单子项 = 2; }
            else if (btn.Name == "比例") { db工作单子项 = 3; }
            subOPAuto1.controlVis((int)db工作单子项);
            工作单子项显示();
        }
        private void btn角度尺寸_Click(object sender, EventArgs e)
        {
            db工作单子项++;
            db工作单子项 = (db工作单子项) % 4;
            subOPAuto1.controlVis((int)db工作单子项);
            工作单子项显示();
        }
        private void 工作单子项显示()
        {
            if ((int)db工作单子项 == 0)
                btn角度尺寸.Image = global::JSZW1000A.Properties.Resources.btm_4档开关1;
            else if ((int)db工作单子项 == 1)
                btn角度尺寸.Image = global::JSZW1000A.Properties.Resources.btm_4档开关2;
            else if ((int)db工作单子项 == 2)
                btn角度尺寸.Image = global::JSZW1000A.Properties.Resources.btm_4档开关3;
            else if ((int)db工作单子项 == 3)
                btn角度尺寸.Image = global::JSZW1000A.Properties.Resources.btm_4档开关4;

            lb工作单_角度尺寸.ForeColor = ((int)db工作单子项 == 0) ? Color.FromArgb(96, 176, 255) : Color.White;
            lb工作单_尺寸.ForeColor = ((int)db工作单子项 == 1) ? Color.FromArgb(96, 176, 255) : Color.White;
            lb工作单_角度.ForeColor = ((int)db工作单子项 == 2) ? Color.FromArgb(96, 176, 255) : Color.White;
            lb工作单_比例.ForeColor = ((int)db工作单子项 == 3) ? Color.FromArgb(96, 176, 255) : Color.White;

        }

        private void btn保存_Click(object sender, EventArgs e)
        {

            // 获取当前配置的文件路径
            string baseDirectory = MainFrm.ConfigStr[1];


            // 如果还没有关联的文件路径，使用另存为逻辑
            if (string.IsNullOrEmpty(MainFrm.ConfigStr[1]))
            {
                btn另存为_Click(sender, e);
                return;
            }

            try
            {
                // 确保目录存在
                if (!Directory.Exists(baseDirectory))
                {
                    Directory.CreateDirectory(baseDirectory);
                }

                // 构建完整文件路径
                string fileName = $"{CurtOrder.Name}.ini";
                string filePath = Path.Combine(baseDirectory, fileName);

                // 生成订单内容
                string orderContent = Generate1Order(CurtOrder.Name, GetCurrentManualStepsForExport());

                if (string.IsNullOrEmpty(orderContent))
                {
                    MessageBox.Show(Strings.Get("MainFrm.Save.EmptyOrderData"));
                    return;
                }
                // 保存文件（无论是否存在都直接覆盖）
                File.WriteAllText(filePath, orderContent);

                // 更新状态
                Console.WriteLine(string.Format(Strings.Get("MainFrm.Save.LogSaved"), filePath));
                MessageBox.Show(string.Format(Strings.Get("MainFrm.Save.SuccessMessage"), CurtOrder.Name),
                                Strings.Get("MainFrm.Save.SuccessTitle"),
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Console.WriteLine(string.Format(Strings.Get("MainFrm.Save.LogSaveError"), ex.Message));
                MessageBox.Show(string.Format(Strings.Get("MainFrm.Save.FailedMessage"), ex.Message),
                                Strings.Get("Common.ErrorTitle"),
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Error);
            }
        }

        private void btn另存为_Click(object sender, EventArgs e)
        {
            saveFileDialog1.Filter = Strings.Get("MainFrm.Save.FileFilter");
            saveFileDialog1.Title = Strings.Get("MainFrm.Save.FileDialogTitle");
            string libraryDirectory = MainFrm.ConfigStr[1];
            saveFileDialog1.InitialDirectory = Directory.Exists(libraryDirectory)
                ? libraryDirectory
                : string.Empty;
            string Autosavename = AutoLoadName();
            saveFileDialog1.FileName = Autosavename;
            DialogResult result = saveFileDialog1.ShowDialog();
            if (result == DialogResult.OK) // 如果用户点击了"保存"按钮
            {
                string filePath = saveFileDialog1.FileName;

                CurtOrder.Name = Path.GetFileNameWithoutExtension(filePath);
                string s = Generate1Order(CurtOrder.Name, GetCurrentManualStepsForExport());

                // 如果文件已存在，则清空原文件内容
                if (File.Exists(filePath))
                {
                    try
                    {
                        // 清空文件内容
                        File.WriteAllText(filePath, "");
                        // 写入新内容
                        File.AppendAllText(filePath, s);
                        RememberOrderLibraryDirectory(filePath);
                        Console.WriteLine(Strings.Get("MainFrm.Save.LogOverwritten"));
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine(string.Format(Strings.Get("MainFrm.Save.LogSaveError"), ex.Message));
                    }
                }
                else // 文件名不重复，直接创建新文件并保存
                {
                    try
                    {
                        // 创建新文件并写入内容
                        File.WriteAllText(filePath, s);
                        RememberOrderLibraryDirectory(filePath);
                        Console.WriteLine(Strings.Get("MainFrm.Save.LogCreated"));
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine(string.Format(Strings.Get("MainFrm.Save.LogCreateError"), ex.Message));
                    }
                }
            }
            else
            {
                Console.WriteLine(Strings.Get("MainFrm.Save.LogCancelled"));
            }
        }

        private void RememberOrderLibraryDirectory(string filePath)
        {
            string? directory = Path.GetDirectoryName(filePath);
            if (string.IsNullOrWhiteSpace(directory))
                return;

            MainFrm.ConfigStr[1] = directory;
            wrtConfigFile("[OtherConfig]", 2);
        }

        private string AutoLoadName()
        {
            System.DateTime ctm = new System.DateTime();
            ctm = System.DateTime.Now; // 取当前年月日时分秒
            string s = ctm.Year.ToString() + String.Format("{0:D2}", ctm.Month)
                + String.Format("{0:D2}", ctm.Day) + "_" + String.Format("{0:D2}", ctm.Hour) +
                String.Format("{0:D2}", ctm.Minute);
            string s1 = s.Substring(2, s.Length - 2);
            string s2 = "Fold_" + s1;
            return s2;
        }

        double db自动工作单选 = 0;

        private void lb自动_折弯预览_Click(object sender, EventArgs e)
        {
            db自动工作单选 = AutoWorksheetPreview;
            切入折弯预览(true);
        }

        private void lb自动_折弯生产_Click(object sender, EventArgs e)
        {
            db自动工作单选 = AutoWorksheetProduction;
            切入折弯预览(true);

        }

        private void 切入折弯预览(bool proc)      //true:折弯预览 false:折弯设置
        {
            int initialFoldOrder = proc ? 0 : subOPAutoView?.CurrentPreviewFoldOrderForLayout ?? 0;
            PrepareSemiAutoPlanForFoldPreview();

            if (proc)
            {
                subOPAutoView = new SubWindows.SubOPAutoView(this, true);
                subOPAutoView.Show();
                ShowAutoSubWindow(subOPAutoView);
                SelectAutoWorksheet(AutoWorksheetPreview);
            }
            else
            {
                subOPAutoSet = new SubWindows.SubOPAutoSet(this, initialFoldOrder);
                subOPAutoSet.Show();
                ShowAutoSubWindow(subOPAutoSet);
            }

            SelectAutoWorksheet(AutoWorksheetPreview);

            pnl锥度设定.Visible = false;
            pnl自动4视图.Visible = true;
            pnl角度尺寸.Visible = false;
            ConfigureFoldPreviewActionButtons(proc);
            HighlightAutoNavigation();
        }
        private void lb自动_快速构图_Click(object sender, EventArgs e)
        {
            切入自动绘图();
        }
        private void lb自动_工作单设定_Click(object sender, EventArgs e)
        {
            切入自动1(false, false);
        }

        private void btn自动_工作单选_Click(object sender, EventArgs e)
        {
            db自动工作单选++;
            db自动工作单选 = (db自动工作单选) % 4;
            工作单显示();
            if (db自动工作单选 == AutoWorksheetQuickDraw)
                切入自动绘图();
            else if (db自动工作单选 == AutoWorksheetSetup)
                切入自动1(false, false);
            else if (db自动工作单选 == AutoWorksheetPreview)
                切入折弯预览(true);
            else if (db自动工作单选 == AutoWorksheetProduction)
            {
                切入折弯预览(true);
            }

        }

        private void EnterMainManualPage()
        {
            btn条款确定.Visible = false;

            if (SubCheckItem != null)
            {
                gpbSubWin.Controls.Remove(SubCheckItem);
                SubCheckItem.Dispose();
                SubCheckItem = null!;
            }

            InitAct();
            fun导航_手动();
            ConfigData[8] = (float)MainFrm.Lang;
            wrtConfigFile("[GlobalSwitch]", 8);
        }

        private void 工作单显示()
        {
            if ((int)db自动工作单选 == AutoWorksheetQuickDraw)
                btn自动_工作单选.Image = global::JSZW1000A.Properties.Resources.btm_4档开关1;
            else if ((int)db自动工作单选 == AutoWorksheetSetup)
                btn自动_工作单选.Image = global::JSZW1000A.Properties.Resources.btm_4档开关2;
            else if ((int)db自动工作单选 == AutoWorksheetPreview)
                btn自动_工作单选.Image = global::JSZW1000A.Properties.Resources.btm_4档开关3;
            else if ((int)db自动工作单选 == AutoWorksheetProduction)
                btn自动_工作单选.Image = global::JSZW1000A.Properties.Resources.btm_4档开关4;

            lb自动_快速构图.ForeColor = ((int)db自动工作单选 == AutoWorksheetQuickDraw) ? Color.FromArgb(96, 176, 255) : Color.White;
            lb自动_工作单设定.ForeColor = ((int)db自动工作单选 == AutoWorksheetSetup) ? Color.FromArgb(96, 176, 255) : Color.White;
            lb自动_折弯预览.ForeColor = ((int)db自动工作单选 == AutoWorksheetPreview) ? Color.FromArgb(96, 176, 255) : Color.White;
            lb自动_折弯生产.ForeColor = ((int)db自动工作单选 == AutoWorksheetProduction) ? Color.FromArgb(96, 176, 255) : Color.White;
        }

        private void cbx材料选择_SelectedIndexChanged(object? sender, EventArgs e)
        {
            //write para
            int id = cbx材料选择.SelectedIndex;
            if (!IsValidAngleAdditIndex(id))
                return;

            EnsureAngleAdditItem(id);
            if (!TryApplyAngleAdditToHmiArrays(id, out string errorMessage))
            {
                MessageBox.Show(errorMessage);
                return;
            }

            AdsWritePlcFloat();
            //write 1 flag
            MainFrm.Hmi_rArray[56] = Convert.ToInt16(cbx材料选择.SelectedIndex);
            MainFrm.ConfigData[MainFrm.L7_ManualOldSelect + 9] = MainFrm.Hmi_rArray[56];
            AdsWritePlc1float(56, MainFrm.Hmi_rArray[56]);
            wrtConfigFile("[ManualOldSelect]", 9);
        }

        internal bool TryApproveSemiAutoPlanForProduction(IReadOnlyList<SemiAutoType> executionSteps)
        {
            SemiAutoPlanValidationResult validation = ValidateCurrentFormalSemiAutoPlan(executionSteps);
            if (!validation.IsAccepted)
            {
                MessageBox.Show(
                    this,
                    validation.Message,
                    Strings.Get("AutoView.Validation.BlockedTitle"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return false;
            }

            if (!validation.RequiresConfirmation)
                return true;

            DialogResult result = MessageBox.Show(
                this,
                Strings.Format("AutoView.Validation.ContinuePrompt", validation.Message),
                Strings.Get("AutoView.Validation.ConfirmTitle"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);
            return result == DialogResult.Yes;
        }

        private void btn发送到半自动_Click(object sender, EventArgs e)
        {
            if (!PrepareCurrentSemiAutoPlanForSend())
                return;

            List<SemiAutoType> executionSteps = BuildExecutionSemiAutoSteps();
            if (!TryApproveSemiAutoPlanForProduction(executionSteps))
                return;

            ConfirmCurrentSemiAutoPlanSent();
            MainFrm.Hmi_bArray[60] = false;
            btn导航_手动.PerformClick();
            subOPManual?.LoadGridFromSteps(executionSteps);
        }

        internal bool PrepareCurrentSemiAutoPlanForSend()
        {
            // 工程单设置页始终按当前正/逆序与上料色面重新生成；
            // 预览页/折弯设置页只发送当前正式方案，绝不重新调用评分器替换它。
            if (currentSemiAutoSendSource == SemiAutoSendSource.EngineeringSetup)
                return create生产序列();

            bool hasCurrentFormalPlan = CurtOrder.lstSemiAuto.Count > 0
                && CurtOrder.生产序列已生成
                && (HasValidSemiAutoGeometryData()
                    || (currentSemiAutoSendSource == SemiAutoSendSource.FoldPreview
                        && string.Equals(
                            CurtOrder.SemiAutoPlanOrigin,
                            SemiAutoPlanOriginGeneratedSelected,
                            StringComparison.Ordinal)));
            if (HasManualSemiAutoEdits() || hasCurrentFormalPlan)
            {
                // 发送必须采用操作员当前正在预览/编辑的正式步骤。
                // 这里只同步派生状态，不重新调用评分器选择其他候选。
                NormalizeGeneratedSemiAutoSequence();
                RebuildSemiAutoDerivedState(ref CurtOrder);
                CurtOrder.生产序列已生成 = true;
                return true;
            }

            // 尚未形成可预览方案时才允许生成器兜底创建首个候选。
            return create生产序列();
        }

        public bool create生产序列(bool showFailureMessage = true)
        {
            ResetSemiAutoManualEditFlag();
            MainFrm.CurtOrder.TaperLength = MainFrm.ParseDisplayLengthOrZero(txb锥度长度.Text);
            SemiAutoGenerationContext context = new SemiAutoGenerationContext(CurtOrder);
            SemiAutoGenerationResult result = GenerateSemiAutoSequence(context);
            if (!result.Success)
            {
                ClearSemiAutoPlanSummary();
                CurtOrder.lstSemiAuto.Clear();
                if (showFailureMessage)
                {
                    MessageBox.Show(
                        this,
                        Strings.Format(
                            "AutoView.Validation.GenerationFailure",
                            result.FailureCode,
                            result.FailureMessage),
                        Strings.Get("AutoView.Validation.BlockedTitle"),
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
                return false;
            }

            CurtOrder.lstSemiAuto = new List<SemiAutoType>(result.Steps);
            MarkCurrentPlanAsGeneratedSelected();
            NormalizeGeneratedSemiAutoSequence();
            RebuildSemiAutoDerivedState(ref CurtOrder);
            // 候选生成阶段已联合后挡位置完成夹持求解；基础四模板可能仍有 Hard，
            // 但必须保留给布置页人工调整。正式下发前 ValidateCurrentFormalSemiAutoPlan
            // 会按调整后的实际步骤重新执行硬校验。
            SetPreviewMessageResource("AutoView.Runtime.SemiAutoSequenceGenerated", result.Steps.Count);
            return true;
        }

        private SemiAutoGenerationResult GenerateSemiAutoSequence(SemiAutoGenerationContext context)
        {
            return GenerateStandardFoldSequence(context);
        }

        private SemiAutoGenerationResult GenerateStandardFoldSequence(SemiAutoGenerationContext context)
        {
            if (!TryValidateSpecialSquashConfiguration(CurtOrder, out string failureCode, out string failureMessage))
            {
                ClearSemiAutoPlanSummary();
                return SemiAutoGenerationResult.Fail(
                    "FoldSequencePlanner",
                    failureCode,
                    failureMessage);
            }

            List<FoldSequenceCandidate> candidates = BuildStandardFoldCandidates(context);
            List<FoldSequenceCandidate> browsableCandidates = BuildBrowsableSemiAutoCandidates(
                candidates,
                context.IsReverse,
                context.IsColorDown,
                preferNoFlip: !context.RequiresFlip);
            FoldSequenceCandidate? selected = SelectPreferredBrowsableSemiAutoCandidate(
                browsableCandidates,
                context.IsReverse,
                context.IsColorDown,
                preferNoFlip: !context.RequiresFlip);
            if (selected == null)
            {
                ClearSemiAutoPlanSummary();
                return SemiAutoGenerationResult.Fail(
                    "FoldSequencePlanner",
                    "NoEditableCandidate",
                    BuildFoldGenerationFailureMessage(candidates));
            }

            int selectedIndex = browsableCandidates.FindIndex(candidate => ReferenceEquals(candidate, selected)) + 1;
            if (selectedIndex <= 0)
                selectedIndex = 1;
            // 候选是按自身的正逆序/色面标志评估通过的；必须回写到当前工作单，
            // 否则派生重算和下发校验会按旧标志重新模拟，把已可行方案误判为硬拒（下发失败）。
            AdoptSemiAutoCandidateOrientation(selected);
            SetPreviewableSemiAutoCandidates(browsableCandidates, selected);
            SetSemiAutoPlanSummary(selectedIndex, browsableCandidates.Count, selected.ScorePenalty);

            if (context.IsTaper)
                CurtOrder.isSlitter = true;

            return SemiAutoGenerationResult.Ok(
                selected.StrategyName,
                new List<SemiAutoType>(selected.Steps),
                selected.DecisionSummary);
        }

        // 由图形边长/角度构造标准折弯步骤序列。只读取传入的 order，不修改任何全局状态，
        // 因此可以安全地为不同"正逆序 × 色面"组合构造候选方案。
        private List<SemiAutoType> BuildStandardFoldSteps(OrderType order, bool is逆序, bool is色下)
        {
            int idx0 = 1;
            double taperExWidth = 0;
            while (order.lengAngle[idx0].TaperWidth > 0)
            {
                taperExWidth += order.lengAngle[idx0].TaperWidth;
                idx0++;
            }
            taperExWidth += order.lengAngle[0].TaperWidth;
            taperExWidth += order.lengAngle[99].TaperWidth;

            List<SemiAutoType> steps = new List<SemiAutoType>();
            int idx = 0;
            double ExLength = order.Width;
            SemiAutoType odrSemi = new SemiAutoType();

            // 首尾挤压/拍扁：每条挤压边生成"预折占位步 + 挤压步"两步，并处理逆序超程逻辑。
            int i1 = 0;
            int iAddr = is逆序 ? 0 : 99;
            while (i1 < 2)
            {
                LengAngle endEdge = order.lengAngle[iAddr];
                bool hasEndFamily = endEdge.挤压方式 == SquashMode.None && endEdge.Angle > 0 && endEdge.Length > 0;
                bool hasEndDouble = endEdge.挤压方式 == SquashMode.Double && endEdge.Length > 0;
                if (hasEndFamily || hasEndDouble)
                {
                    int squashDirection = ResolveSquashDirectionFromEdge(endEdge, is色下);
                    int endAngle = Convert.ToInt32(endEdge.Angle);
                    bool isOuterSquash = IsOuterSquashEndAngle(endAngle);
                    SquashMode endMode = hasEndDouble ? SquashMode.Double : SquashMode.None;
                    ExLength -= endEdge.Length;
                    taperExWidth -= endEdge.TaperWidth;
                    odrSemi.折弯序号 = (idx + 1);
                    odrSemi.行动类型 = SemiAutoActionFold;
                    odrSemi.折弯方向 = squashDirection;
                    odrSemi.折弯角度 = (iAddr == 0) ? LegacySemiAutoHeadAngle : LegacySemiAutoTailAngle;
                    odrSemi.回弹值 = 0.00;
                    odrSemi.后挡位置 = RoundBackGaugePosition(ExLength);
                    odrSemi.抓取类型 = SelectSemiAutoGripType(ExLength);
                    odrSemi.松开高度 = (odrSemi.折弯方向 == 0) ? 0 : 1;
                    odrSemi.翻板收缩值 = GetDefaultSemiAutoRetractValue();
                    odrSemi.重新抓取 = 0;
                    odrSemi.锥度斜率 = CalcTaperSlope(order.TaperLength, taperExWidth, ExLength);
                    odrSemi.长角序号 = (iAddr == 0) ? 0 : 99;
                    odrSemi.is色下 = is色下;
                    odrSemi.操作提示 = isOuterSquash ? SemiAutoHintPlaceAtClamp : 0;
                    odrSemi.同步外压 = false;
                    odrSemi.挤压方式 = endMode;

                    if ((iAddr == 0 && is逆序) || (iAddr == 99 && !is逆序))        //首挤压+逆序,
                    {
                        is色下 = !is色下;

                        if (!isOuterSquash)
                            odrSemi.操作提示 = 1;
                        is逆序 = !is逆序;       //这种条件下的第1下拍扁为换序
                    }
                    odrSemi.内外选择 = is逆序 ? 1 : 0;
                    if (odrSemi.操作提示 == 1)
                        is逆序 = !is逆序;       //如翻面,再换序
                    odrSemi.坐标序号 = (iAddr == 99) ? order.pxList.Count - 1 : 0;

                    idx++;
                    steps.Add(odrSemi);

                    //  挤压作为单独条目
                    odrSemi.折弯序号 = (idx + 1);
                    odrSemi.行动类型 = ResolveSquashActionTypeFromEdge(endEdge);
                    odrSemi.折弯方向 = squashDirection;
                    odrSemi.折弯角度 = 0.0;
                    odrSemi.回弹值 = 0.00;
                    odrSemi.后挡位置 = RoundBackGaugePosition(ExLength + GetSquashBackGaugeCompensation(odrSemi.行动类型, squashDirection));
                    odrSemi.抓取类型 = steps[steps.Count - 1].抓取类型;
                    odrSemi.松开高度 = (i1 == 0 && order.lengAngle[99 - iAddr].Angle > 0 && order.lengAngle[99 - iAddr].Length > 0)
                        ? 2
                        : 0;
                    odrSemi.翻板收缩值 = GetDefaultSemiAutoRetractValue();
                    odrSemi.重新抓取 = 0;
                    odrSemi.锥度斜率 = CalcTaperSlope(order.TaperLength, taperExWidth, ExLength);
                    odrSemi.长角序号 = (iAddr == 0) ? 0 : 99;
                    odrSemi.坐标序号 = (iAddr == 0) ? 0 : order.pxList.Count - 1;
                    odrSemi.操作提示 = isOuterSquash ? SemiAutoHintPlaceAtClamp : 0;
                    odrSemi.同步外压 = false;
                    odrSemi.挤压方式 = endMode;
                    idx++;
                    steps.Add(odrSemi);

                    if (hasEndDouble)
                        idx = AppendDoubleSquashFollowUpStep(steps, ref odrSemi, ref idx, ExLength, taperExWidth, order.TaperLength);
                }
                iAddr = 99 - iAddr;
                i1++;
            }

            int max = 1;
            while (order.lengAngle[max].Length > 0)
                max++;

            // 中间折弯边：长角序号始终关联被消耗的实体边；坐标序号才是图形折弯点。
            // 正序从 1 折到 max-2（角度取下一条边，实体边与折弯点同号），
            // 逆序从 max-1 折到 2（角度取本边，实体边 j 在折弯点 j-1 处折）。
            // 中间/双挤压边若落在残余基准边（正序 max-1 / 逆序 1）仍须生成挤压步。
            bool forward = !is逆序;
            for (int j = forward ? 1 : max - 1; forward ? j <= max - 1 : j >= 1; j += forward ? 1 : -1)
            {
                bool isResidualBase = forward ? j == max - 1 : j == 1;
                if (IsSpecialSquashEdge(order.lengAngle[j]))
                {
                    idx = AppendMiddleSpecialSquashSteps(
                        steps,
                        order,
                        j,
                        ref ExLength,
                        ref taperExWidth,
                        ref is逆序,
                        is色下,
                        ref idx);
                    continue;
                }

                if (isResidualBase)
                    continue;
                if (forward && j >= max - 1)
                    continue;
                if (!forward && j <= 1)
                    continue;

                int angleIndex = forward ? j + 1 : j;
                int coordinateIndex = forward ? j : j - 1;
                double edgeAngle = order.lengAngle[angleIndex].Angle;
                // 下一边是中间/双挤压时，拐入角取本边 Angle，避免把 ±180 当成普通折。
                if (forward && angleIndex < order.lengAngle.Length && IsSpecialSquashEdge(order.lengAngle[angleIndex]))
                    edgeAngle = order.lengAngle[j].Angle;

                ExLength -= order.lengAngle[j].Length;
                taperExWidth -= order.lengAngle[j].TaperWidth;
                odrSemi.折弯序号 = (idx + 1);
                odrSemi.行动类型 = SemiAutoActionFold;
                odrSemi.折弯方向 = ((!is色下 && edgeAngle > 0) || (is色下 && edgeAngle < 0)) ? 0 : 1;
                odrSemi.折弯角度 = Math.Abs(edgeAngle);
                odrSemi.回弹值 = (edgeAngle > 0) ? order.TopSpring : order.BtmSpring;
                odrSemi.后挡位置 = RoundBackGaugePosition(ExLength);
                odrSemi.抓取类型 = SelectSemiAutoGripType(ExLength);
                odrSemi.松开高度 = 0;
                odrSemi.翻板收缩值 = GetDefaultSemiAutoRetractValue();
                odrSemi.重新抓取 = 0;
                odrSemi.锥度斜率 = CalcTaperSlope(order.TaperLength, taperExWidth, ExLength);
                odrSemi.操作提示 = 0;
                odrSemi.同步外压 = false;
                odrSemi.挤压方式 = SquashMode.None;
                odrSemi.长角序号 = j;
                odrSemi.坐标序号 = coordinateIndex;
                odrSemi.内外选择 = is逆序 ? 1 : 0;
                odrSemi.is色下 = is色下;
                idx++;
                steps.Add(odrSemi);
            }

            return steps;
        }

        private int AppendMiddleSpecialSquashSteps(
            List<SemiAutoType> steps,
            OrderType order,
            int edgeIndex,
            ref double remainingLength,
            ref double remainingTaperWidth,
            ref bool isReverse,
            bool isColorDown,
            ref int idx)
        {
            LengAngle edge = order.lengAngle[edgeIndex];
            SquashMode mode = edge.挤压方式;
            int squashDir = ResolveSquashDirectionFromEdge(edge, isColorDown);
            int actionType = ResolveSquashActionTypeFromEdge(edge);
            remainingLength -= edge.Length;
            remainingTaperWidth -= edge.TaperWidth;

            SemiAutoType placeholder = new SemiAutoType
            {
                折弯序号 = idx + 1,
                行动类型 = SemiAutoActionFold,
                折弯方向 = squashDir,
                折弯角度 = MidSquashPlaceholderAngle,
                回弹值 = 0,
                后挡位置 = RoundBackGaugePosition(remainingLength),
                抓取类型 = SelectSemiAutoGripType(remainingLength),
                松开高度 = squashDir == 0 ? 0 : 1,
                翻板收缩值 = GetDefaultSemiAutoRetractValue(),
                重新抓取 = 0,
                锥度斜率 = CalcTaperSlope(order.TaperLength, remainingTaperWidth, remainingLength),
                长角序号 = edgeIndex,
                坐标序号 = edgeIndex,
                is色下 = isColorDown,
                内外选择 = isReverse ? 1 : 0,
                操作提示 = 0,
                同步外压 = false,
                挤压方式 = mode,
            };
            idx++;
            steps.Add(placeholder);

            SemiAutoType squash = placeholder;
            squash.折弯序号 = idx + 1;
            squash.行动类型 = actionType;
            squash.折弯角度 = 0;
            squash.后挡位置 = RoundBackGaugePosition(
                remainingLength + GetSquashBackGaugeCompensation(actionType, squashDir));
            squash.松开高度 = 0;
            squash.抓取类型 = placeholder.抓取类型;
            squash.挤压方式 = mode;
            idx++;
            steps.Add(squash);

            if (mode == SquashMode.Double)
                idx = AppendDoubleSquashFollowUpStep(steps, ref squash, ref idx, remainingLength, remainingTaperWidth, order.TaperLength);

            return idx;
        }

        private static int AppendDoubleSquashFollowUpStep(
            List<SemiAutoType> steps,
            ref SemiAutoType primarySquash,
            ref int idx,
            double remainingLength,
            double remainingTaperWidth,
            double taperLength)
        {
            SemiAutoType second = primarySquash;
            second.折弯序号 = idx + 1;
            second.后挡位置 = RoundBackGaugePosition(primarySquash.后挡位置 + GetDoubleSquashBackGaugeOffset());
            second.锥度斜率 = CalcTaperSlope(taperLength, remainingTaperWidth, remainingLength);
            second.挤压方式 = SquashMode.Double;
            second.松开高度 = 0;
            idx++;
            steps.Add(second);
            primarySquash = second;
            return idx;
        }

        private static double CalcTaperSlope(double taperLength, double remainingTaperWidth, double remainingLength)
        {
            return taperLength == 0 ? 0 : (remainingTaperWidth - remainingLength) / taperLength * 100000;
        }

        private void btnMsgClr_Click(object sender, EventArgs e)
        {
            runtimeMessages.Clear();
            richMsgInfo.Clear();
        }

        private void MainFrm_FormClosing(object sender, FormClosingEventArgs e)
        {
            string message = Strings.Get("MainFrm.Exit.ConfirmMessage");
            string caption = Strings.Get("MainFrm.Exit.ConfirmTitle");
            MessageBoxButtons buttons = MessageBoxButtons.OKCancel;
            DialogResult result = MessageBox.Show(message, caption, buttons);
            if (result != DialogResult.OK)
                e.Cancel = true;
            if (AdsConn)
            {
                ReleaseIoReadHandles();
                adsClient.Dispose();
            }
        }

        private void sw锥度设定_Click(object sender, EventArgs e)
        {
            bool old1 = MainFrm.CurtOrder.isTaper;
            MainFrm.CurtOrder.isTaper = !MainFrm.CurtOrder.isTaper;
            Change锥度设定(!old1 && MainFrm.CurtOrder.isTaper);
        }

        private void Change锥度设定(bool b)
        {
            MainFrm.Hmi_rArray[0] = Convert.ToSingle(MainFrm.CurtOrder.TaperLength);
            txb锥度长度.Text = MainFrm.FormatDisplayLength(MainFrm.CurtOrder.TaperLength);

            sw锥度设定.BackgroundImage = MainFrm.CurtOrder.isTaper ? global::JSZW1000A.Properties.Resources.sw_左右小开关1 : global::JSZW1000A.Properties.Resources.sw_左右小开关0;
            lb锥度单位.Visible = txb锥度长度.Visible = MainFrm.CurtOrder.isTaper;

            MainFrm.Hmi_bArray[15] = MainFrm.CurtOrder.isTaper;

            subOPAuto1.reCreateTaperTxb(b);
            AdsWritePlc1Bit(15, MainFrm.Hmi_bArray[15]);
            MainFrm.Hmi_rArray[0] = Convert.ToSingle(MainFrm.CurtOrder.TaperLength);
            AdsWritePlc1float(0, MainFrm.Hmi_rArray[0]);
        }

        private void txb锥度长度_KeyDown(object sender, KeyEventArgs e)
        {
            TextBox txb = (TextBox)sender;
            if (e.KeyCode == Keys.Enter)
            {
                if (MainFrm.TryParseDisplayLength(txb.Text, out double taperLengthMm))
                {
                    MainFrm.CurtOrder.TaperLength = taperLengthMm;
                    txb.Text = MainFrm.FormatDisplayLength(taperLengthMm);
                }
            }
            MainFrm.Hmi_rArray[0] = Convert.ToSingle(MainFrm.CurtOrder.TaperLength);
            AdsWritePlc1float(0, MainFrm.Hmi_rArray[0]);
        }

        private void btn手动强制_Click(object sender, EventArgs e)
        {
            FrmForceMan dlgForceMan = new FrmForceMan(this);
            dlgForceMan.StartPosition = FormStartPosition.Manual;
            dlgForceMan.Location = new Point(270, 300);
            dlgForceMan.ShowDialog();
        }

        private void btn折弯预览_Click(object sender, EventArgs e)
        {
            string? mode = btn折弯预览.Tag as string;
            if (mode == FoldPreviewButtonModePreview)
            {
                切入折弯预览(true);
            }
            else if (mode == FoldPreviewButtonModeLayout)
            {
                切入折弯预览(false);
            }
        }



        int tLoadData = 0;

        int Delay0 = 0;
        private void timer1s_Tick(object sender, EventArgs e)
        {
            lb实际压力值.Text = Hmi_rArray[32].ToString("f1");
            lbMT1.Text = FormatDisplayLength(Hmi_rArray[21]);
            lbMT2.Text = FormatDisplayLength(Hmi_rArray[22]);
            lbMT3.Text = FormatDisplayLength(Hmi_rArray[23]);
            lbMT4.Text = FormatDisplayLength(Hmi_rArray[24]);
            lbMT5.Text = (lbMT5.Visible) ? FormatDisplayLength(Hmi_rArray[25]) : "0.0";
            lbMT6.Text = (lbMT6.Visible) ? FormatDisplayLength(Hmi_rArray[36]) : "0.0";
            lbMT7.Text = (lbMT7.Visible) ? FormatDisplayLength(Hmi_rArray[37]) : "0.0";
            lbMT8.Text = (lbMT8.Visible) ? FormatDisplayLength(Hmi_rArray[38]) : "0.0";
            lbMT9.Text = (lbMT9.Visible) ? FormatDisplayLength(Hmi_rArray[41]) : "0.0";

            if (Hmi_rArray[32] > 2 && Hmi_rArray[32] <= 5)
                pnlPressure.BackgroundImage = global::JSZW1000A.Properties.Resources.Pressure1;
            else if (Hmi_rArray[32] > 5 && Hmi_rArray[32] <= 8)
                pnlPressure.BackgroundImage = global::JSZW1000A.Properties.Resources.Pressure2;
            else if (Hmi_rArray[32] > 8)
                pnlPressure.BackgroundImage = global::JSZW1000A.Properties.Resources.Pressure3;
            else
                pnlPressure.BackgroundImage = global::JSZW1000A.Properties.Resources.Pressure0;
            if (Hmi_bArray[12])     //激光挡指禁用
                lb激光挡指.Image = global::JSZW1000A.Properties.Resources.LED_red;
            else
                lb激光挡指.Image = Hmi_bArray[23] ? global::JSZW1000A.Properties.Resources.LED_blue : null;
            lbLED_white.Image = Hmi_bArray[24] ? global::JSZW1000A.Properties.Resources.LED_white : null;
            lbLED_yellow.Image = Hmi_bArray[25] ? global::JSZW1000A.Properties.Resources.LED_yellow : null;
            lbLED_green1.Image = Hmi_bArray[26] ? global::JSZW1000A.Properties.Resources.LED_green : null;
            lbLED_green2.Image = Hmi_bArray[27] ? global::JSZW1000A.Properties.Resources.LED_green : null;
            lbLED_green3.Image = Hmi_bArray[28] ? global::JSZW1000A.Properties.Resources.LED_green : null;
            lbLED_green4.Image = Hmi_bArray[29] ? global::JSZW1000A.Properties.Resources.LED_green : null;

            lbServoRdy.BackColor = Hmi_bArray[30] ? Color.Green : Color.Red;
            lbCoupling.BackColor = Hmi_bArray[31] ? Color.Green : Color.SkyBlue;

            lbTSlide.BackColor = Hmi_bArray[32] ? Color.Green : Color.Gray;
            lbTFold.BackColor = Hmi_bArray[33] ? Color.Green : Color.Gray;
            lbBSlide.BackColor = Hmi_bArray[34] ? Color.Green : Color.Gray;
            lbBFold.BackColor = Hmi_bArray[35] ? Color.Green : Color.Gray;
            label6.BackColor = Hmi_bArray[36] ? Color.Green : Color.Gray;
            label19.BackColor = Hmi_bArray[37] ? Color.Green : Color.Gray;
            label12.BackColor = Hmi_bArray[38] ? Color.Green : Color.Gray;
            label20.ForeColor = Hmi_bArray[39] ? Color.Green : Color.Gray;

            lb钳口移动F.BackColor = Hmi_bArray[100] ? Color.Green : Color.Gray;
            lb钳口移动M.BackColor = Hmi_bArray[101] ? Color.Green : Color.Gray;
            lb钳口移动R.BackColor = Hmi_bArray[102] ? Color.Green : Color.Gray;
            lb纵切0S.BackColor = Hmi_bArray[104] ? Color.Green : Color.Gray;
            lb纵切0L.BackColor = Hmi_bArray[105] ? Color.Green : Color.Gray;
            lb纵切1S.BackColor = Hmi_bArray[106] ? Color.Green : Color.Gray;
            lb纵切1L.BackColor = Hmi_bArray[107] ? Color.Green : Color.Gray;

            sw锥度设定.BackgroundImage = MainFrm.Hmi_bArray[15] ? global::JSZW1000A.Properties.Resources.sw_左右小开关1 : global::JSZW1000A.Properties.Resources.sw_左右小开关0;
            lb锥度单位.Visible = txb锥度长度.Visible = MainFrm.Hmi_bArray[15];
            txbPumpASpd.Text = Hmi_rArray[34].ToString("f1");
            txbPumpBSpd.Text = Hmi_rArray[35].ToString("f1");
            txbOilTemp.Text = Hmi_rArray[33].ToString("f1");
            if (MainFrm.Hmi_rArray[33] < 30.0) txbOilTemp.ForeColor = Color.White;
            else if (MainFrm.Hmi_rArray[33] >= 30.0 && MainFrm.Hmi_rArray[33] <= 55.0) txbOilTemp.ForeColor = Color.Yellow;
            else txbOilTemp.ForeColor = Color.Red;
            lbOilLevel.Text = Hmi_bArray[103]
                ? Strings.Get("MainFrm.OilLevel.Low")
                : Strings.Get("MainFrm.OilLevel.Normal");


            lbOilLevel.ForeColor = Hmi_bArray[103] ? Color.Red : Color.White;
            UpdateFormalPlanActionButtonTexts();

            if (tLoadData < 4 && !AdsConn)
                tLoadData++;
            else if (tLoadData < 999)
            {
                tLoadData = 999;
                gbl_BootOK = true;
            }



            switch (Delay0)
            {
                case 0:
                    if (MainFrm.AdsConn)
                        Delay0++;
                    break;
                case 1:
                case 2:
                    Delay0++;
                    break;
                case 3:
                    //cbx材料选择.SelectedIndex = Convert.ToInt32(MainFrm.Hmi_rArray[56]);
                    break;
            }

            lbDateTime.Text = DateTime.Now.ToString();
            sw单工双工.BackgroundImage = MainFrm.Hmi_bArray[0] ? global::JSZW1000A.Properties.Resources.btm_单工双工1 : global::JSZW1000A.Properties.Resources.btm_单工双工0;
            sw轻型重型.BackgroundImage = MainFrm.Hmi_bArray[1] ? global::JSZW1000A.Properties.Resources.btm_轻重型1 : global::JSZW1000A.Properties.Resources.btm_轻重型0;

            pnl单工.BackgroundImage = MainFrm.Hmi_bArray[0] ? global::JSZW1000A.Properties.Resources.Simplex3_zh_CHS : global::JSZW1000A.Properties.Resources.Simplex1_zh_CHS;
            pnl双工.BackgroundImage = MainFrm.Hmi_bArray[0] ? global::JSZW1000A.Properties.Resources.Duplex1_zh_CHS : global::JSZW1000A.Properties.Resources.Duplex3_zh_CHS;
            pnl轻型.BackgroundImage = MainFrm.Lang == 0 ?
                (MainFrm.Hmi_bArray[1] ? global::JSZW1000A.Properties.Resources.Light2_zh_CHS : global::JSZW1000A.Properties.Resources.Light1_zh_CHS) :
                (MainFrm.Hmi_bArray[1] ? global::JSZW1000A.Properties.Resources.Light2 : global::JSZW1000A.Properties.Resources.Light1);

            pnl重型.BackgroundImage = MainFrm.Lang == 0 ?
                (MainFrm.Hmi_bArray[1] ? global::JSZW1000A.Properties.Resources.Heavy1_zh_CHS : global::JSZW1000A.Properties.Resources.Heavy2_zh_CHS) :
                (MainFrm.Hmi_bArray[1] ? global::JSZW1000A.Properties.Resources.Heavy1 : global::JSZW1000A.Properties.Resources.Heavy2);

            RefreshMainModeOverlayState();

            lb夹钳高度.Text = FormatDisplayLength(Hmi_rArray[20]);
            lb成型角度.Text = Hmi_rArray[28].ToString("f1");
            lb翻板角度.Text = Hmi_rArray[30].ToString("f1");

            if (MainFrm.Hmi_iArray[20] == 3)
                pnl模式显示.BackgroundImage = global::JSZW1000A.Properties.Resources.Manual;
            else if (MainFrm.Hmi_iArray[20] == 4)
                pnl模式显示.BackgroundImage = global::JSZW1000A.Properties.Resources.Bike;
            else if (MainFrm.Hmi_iArray[20] == 5)
                pnl模式显示.BackgroundImage = global::JSZW1000A.Properties.Resources.Slit6;
            else
                pnl模式显示.BackgroundImage = global::JSZW1000A.Properties.Resources.null0;

            pnlOperator1.Visible = MainFrm.Hmi_iArray[21] >= 1;
            pnlOperator2.Visible = MainFrm.Hmi_iArray[21] >= 2;
            //pnlOperator3.Visible = MainFrm.Hmi_iArray[21] >= 3;
            //pnlOperator4.Visible = MainFrm.Hmi_iArray[21] >= 4;

            //------------------------------------  richTextBox 提示消息  -------------------------------------------

            for (int i = 0; i < 14; i++)
            {
                short p = Convert.ToInt16(Math.Pow(2, i));
                if ((Hmi_iArray[26] & p) != (lastErrCode26 & p) && ((Hmi_iArray[26] & p) == p))     //不等,且为1
                    msgAdd(LocalizationText.ErrorMessage(i));
            }
            lastErrCode26 = Hmi_iArray[26];

            for (int i = 0; i < 14; i++)
            {
                short p = Convert.ToInt16(Math.Pow(2, i));
                if ((Hmi_iArray[24] & p) != (lastWarnCode24 & p) && ((Hmi_iArray[24] & p) == p))
                    msgAdd(LocalizationText.WarningMessage(i));
            }
            lastWarnCode24 = Hmi_iArray[24];

            if (Hmi_iArray[22] != lastTipCode22 && Hmi_iArray[22] > 0)
                msgAdd(Strings.Get("MainFrm.TipPrefix") + LocalizationText.TipMessage(0, Hmi_iArray[22]));
            lastTipCode22 = Hmi_iArray[22];
            RefreshRuntimeDiagnostics();



            //-----------------------------Tip Windows Message--------------------------------------------------
            if ((Hmi_iArray[22]) != (lastTipWinCode22) && Hmi_iArray[22] > 0)
            {
                lastTipWinCode22 = Hmi_iArray[22];
                ShowOrReplaceTip(LocalizationText.TipMessage(0, Hmi_iArray[22]));
            }
            if (Hmi_iArray[22] == 0)
            {
                lastTipWinCode22 = Hmi_iArray[22];
                CloseActiveTip();
            }



            //if (false && !bTipFlag)
            //{
            //    FrmTips dlgTips = new FrmTips(this,new string s);
            //    dlgTips.StartPosition = FormStartPosition.Manual;
            //    dlgTips.Location = new Point(500, 200);
            //    bTipFlag = true;
            //    dlgTips.ShowDialog();

            //}



        }
        short lastErrCode26 = 0;
        short lastWarnCode24 = 0;

        private void lb激光挡指_Click(object sender, EventArgs e)
        {
            Hmi_bArray[12] = !Hmi_bArray[12];
            AdsWritePlc1Bit(12, Hmi_bArray[12]);
        }

        short lastTipCode22 = 0;
        short lastTipWinCode22 = 0;
        public bool bTipFlag = false;
        private FrmTips? activeTip;
        private readonly List<RuntimeMessage> runtimeMessages = new();
        private RuntimeMessage? previewMessage;

        private sealed class RuntimeMessage
        {
            private readonly DateTime timestamp;
            private readonly string? resourceKey;
            private readonly object[] arguments;
            private readonly string? literalText;

            private RuntimeMessage(DateTime timestamp, string? resourceKey, object[] arguments, string? literalText)
            {
                this.timestamp = timestamp;
                this.resourceKey = resourceKey;
                this.arguments = arguments;
                this.literalText = literalText;
            }

            public static RuntimeMessage FromLiteral(string text)
            {
                return new RuntimeMessage(DateTime.Now, null, Array.Empty<object>(), text);
            }

            public static RuntimeMessage FromResource(string key, object[] arguments)
            {
                return new RuntimeMessage(DateTime.Now, key, arguments, null);
            }

            public string ToDisplayText()
            {
                string text = resourceKey == null
                    ? literalText ?? string.Empty
                    : FormatRuntimeMessage(resourceKey, arguments);
                return "[" + timestamp.ToString("T", DateTimeFormatInfo.InvariantInfo) + "] " + text;
            }
        }

        void msgAdd(string s)      //i:  0-msg  1:warn   2:error
        {
            runtimeMessages.Insert(0, RuntimeMessage.FromLiteral(s));
            RenderRuntimeMessageArea();
        }

        public void AddRuntimeMessage(string s)
        {
            msgAdd(s);
        }

        public void AddRuntimeMessageResource(string resourceKey, params object[] arguments)
        {
            runtimeMessages.Insert(0, RuntimeMessage.FromResource(resourceKey, arguments));
            RenderRuntimeMessageArea();
        }

        public void SetPreviewMessageResource(string resourceKey, params object[] arguments)
        {
            previewMessage = RuntimeMessage.FromResource(resourceKey, arguments);
        }

        internal static string FormatRuntimeMessage(string resourceKey, params object[] arguments)
        {
            return Strings.Format(resourceKey, arguments);
        }

        public string GetRuntimeMessagesSnapshot()
        {
            string history = string.Join(Environment.NewLine, runtimeMessages.ConvertAll(message => message.ToDisplayText()));
            return string.Join(
                Environment.NewLine,
                new[] { runtimeDiagnosticText, history }.Where(text => !string.IsNullOrWhiteSpace(text)));
        }

        public string GetPreviewMessageSnapshot()
        {
            return previewMessage?.ToDisplayText() ?? string.Empty;
        }

        public void ShowTips(int i, int j)
        {
            ShowOrReplaceTip(LocalizationText.TipMessage(i, j));
        }

        private void ShowOrReplaceTip(string message)
        {
            CloseActiveTip();

            FrmTips tip = new(this, message)
            {
                StartPosition = FormStartPosition.Manual,
                Location = new Point(500, 200)
            };
            activeTip = tip;
            bTipFlag = true;
            tip.Disposed += (_, _) =>
            {
                if (ReferenceEquals(activeTip, tip))
                {
                    activeTip = null;
                    bTipFlag = false;
                }
            };
            tip.Show(this);
        }

        private void CloseActiveTip()
        {
            FrmTips? tip = activeTip;
            activeTip = null;
            bTipFlag = false;
            if (tip != null && !tip.IsDisposed)
                tip.Close();
        }

        public void gbl装载材料MouseDown()
        {
            Hmi_bArray[67] = true;
            AdsWritePlc1Bit(67, Hmi_bArray[67]);
        }

        public void gbl装载材料MouseUp()
        {
            Hmi_bArray[67] = false;
            AdsWritePlc1Bit(67, Hmi_bArray[67]);
        }

        public void gbl开始自动Click(bool IsSlitter, bool IsCreate)
        {
            for (int i = 0; i < MainFrm.Hmi_iSemiAuto.Length; i++)
            {
                MainFrm.Hmi_iSemiAuto[i] = 0;
            }
            if (IsCreate)
            {
                if (!create生产序列())           //  --->MainFrm.CurtOrder.lstSemiAuto
                    return;
            }

            if (!Create生产数据(IsSlitter))      //  --->MainFrm.Hmi_iSemiAuto
                return;

            AdsWritePlc_SemiAuto();
        }
        public void gbl开始自动MouseDown()
        {
            MainFrm.Hmi_bArray[71] = false;
            AdsWritePlc1Bit(71, MainFrm.Hmi_bArray[71]);

            if (MainFrm.Hmi_iArray[0] == 6)
                MainFrm.Hmi_iArray[0] = 3;
            else
                MainFrm.Hmi_iArray[0] = 6;
            AdsWritePlc1Int(0, MainFrm.Hmi_iArray[0]);
        }
        public void gbl开始自动MouseUp()
        {
            //MainFrm.Hmi_bArray[70] = true;
            //AdsWritePlc1Bit(70, MainFrm.Hmi_bArray[70]);
        }

        public void gblSpringSt(float ftTop, float ftBtm)
        {
            MainFrm.ConfigData[MainFrm.L7_ManualOldSelect + 10] = ftTop;
            wrtConfigFile("[ManualOldSelect]", 10);
            MainFrm.ConfigData[MainFrm.L7_ManualOldSelect + 11] = ftBtm;
            wrtConfigFile("[ManualOldSelect]", 11);
            MainFrm.SpringTop = ftTop;
            MainFrm.SpringBtm = ftBtm;
        }


        private bool Create生产数据(bool IsSlitter)
        {
            List<SemiAutoType> executionSteps = BuildExecutionSemiAutoSteps();
            if (!TryApproveSemiAutoPlanForProduction(executionSteps))
                return false;

            RefreshSemiAutoExtensionProtocolStatus();
            if (HasMidSquashPlcCapability(MainFrm.Plc_iSemiAutoExtStatus))
                semiAutoDownloadToken = MainFrm.Plc_iSemiAutoExtStatus[2];
            semiAutoDownloadToken = semiAutoDownloadToken >= short.MaxValue || semiAutoDownloadToken < 0
                ? (short)1
                : (short)(semiAutoDownloadToken + 1);
            if (!TryPackSemiAutoPlanForPlc(
                    executionSteps,
                    MainFrm.Hmi_iSemiAuto,
                    MainFrm.Hmi_iSemiAutoExt,
                    MainFrm.Plc_iSemiAutoExtStatus,
                    semiAutoDownloadToken,
                    out string protocolError))
            {
                MessageBox.Show(
                    this,
                    protocolError,
                    Strings.Get("AutoView.Validation.BlockedTitle"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        private void btnFeed_Click(object sender, EventArgs e)
        {
            FrmFeed dlgFeed = new FrmFeed(this);
            dlgFeed.StartPosition = FormStartPosition.Manual;
            dlgFeed.Location = new Point(270, 200);
            dlgFeed.ShowDialog();



        }

        private void btnOutFeed_Click(object sender, EventArgs e)
        {
            using FrmOutFeed dlgOutFeed = new(this);
            dlgOutFeed.StartPosition = FormStartPosition.Manual;
            dlgOutFeed.Location = new Point(300, 180);
            dlgOutFeed.ShowDialog();
        }

        private void btn三维_Click(object sender, EventArgs e)
        {
            subOPAuto1?.ToggleWorkpiece3D();
        }

        private void btn旋转_Click(object sender, EventArgs e)
        {
            subOPAuto1?.RotateWorkpieceView(clockwise: true);
        }

        private void btn颜色侧翻_Click(object sender, EventArgs e)
        {
            subOPAuto1?.FlipColorSide();
        }

        private void btn重置视图_Click(object sender, EventArgs e)
        {
            if (HasManualSemiAutoEdits())
            {
                DialogResult result = MessageBox.Show(
                    Strings.Get("MainFrm.ResetViewManualEdits.Message", "当前步骤表已手工修改，重置视图将丢弃这些修改并重新生成候选方案。是否继续？"),
                    Strings.Get("MainFrm.ResetViewManualEdits.Title", "确认重置视图"),
                    MessageBoxButtons.OKCancel,
                    MessageBoxIcon.Question);
                if (result != DialogResult.OK)
                    return;
            }

            ResetSemiAutoManualEditFlag();
            create生产序列(showFailureMessage: false);
            CurtOrder.生产序列已生成 = true;
            subOPAutoView?.stPreView();
        }

        public void ReturnToFoldPreviewFromLayout()
        {
            切入折弯预览(true);
        }

    }
}
