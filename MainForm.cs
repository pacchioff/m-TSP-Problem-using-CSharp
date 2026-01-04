using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace 遗传算法解决单商旅问题
{
    public partial class MainForm : Form
    {
        // 私有字段
        private mTSPProblem mTSPProblem;
        private mTSPGeneticAlgorithm mTSPGA;
        private System.Windows.Forms.Timer animationTimer;
        private int currentGeneration = 0;
        private bool isRunning = false;
        private bool isDirty = true;

        // 绘图设置
        private const int MARGIN = 60;  // 增加边距以容纳坐标轴
        private const int CITY_RADIUS = 8;
        private const int CITY_FONT_SIZE = 8;

        // 用于绘图的缓存
        private Bitmap mapBuffer;
        private Graphics mapGraphics;
        private object drawLock = new object();

        // 坐标轴范围
        private double mapMinX = 0;
        private double mapMaxX = 100;
        private double mapMinY = 0;
        private double mapMaxY = 100;

        //折线图相关
        // 在类定义中添加私有字段
        private List<GenerationRecord> chartData = new List<GenerationRecord>();
        private const int CHART_UPDATE_INTERVAL = 5; // 每5代更新一次图表
        private Bitmap chartBuffer;
        private Graphics chartGraphics;
        private bool isChartDirty = true;

        public MainForm()
        {
            InitializeComponent();
            SetupTimer();
            SetupForm();
        }

        private void SetupTimer()
        {
            animationTimer = new System.Windows.Forms.Timer();
            animationTimer.Interval = 150;
            animationTimer.Tick += AnimationTimer_Tick;
        }

        private void SetupForm()
        {
            this.Text = "遗传算法解决带约束的多人旅行商问题(m-TSP)";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.DoubleBuffered = true;

            // 设置panelMap的双缓冲
            typeof(Panel).InvokeMember("DoubleBuffered",
                System.Reflection.BindingFlags.SetProperty |
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic,
                null, panelMap, new object[] { true });

            // 设置事件
            panelMap.Paint += PanelMap_Paint;
            panelData.Paint += PanelData_Paint; // 新增
            panelData.Resize += PanelData_Resize; // 新增
            panelMap.Resize += PanelMap_Resize;
            btnStart.Click += BtnStart_Click;
            btnExport.Click += BtnExport_Click;
            btnRefresh.Click += BtnRefresh_Click;

            // 设置panelData的双缓冲
            typeof(Panel).InvokeMember("DoubleBuffered",
                System.Reflection.BindingFlags.SetProperty |
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic,
                null, panelData, new object[] { true });

            // 初始化图表缓存
            InitializeChartBuffer();

            // 设置信息框字体
            txtInfo.Font = new Font("Consolas", 9);
            txtInfo.DetectUrls = false;

            // 初始化绘图缓存
            InitializeMapBuffer();

            // 初始信息
            DisplayInitialInfo();

            // 移除城市数量控件，调整布局
            RemoveCityCountControls();
        }

        // 添加初始化图表的方法
        private void InitializeChartBuffer()
        {
            if (panelData.Width > 0 && panelData.Height > 0)
            {
                chartBuffer?.Dispose();
                chartGraphics?.Dispose();

                chartBuffer = new Bitmap(panelData.Width, panelData.Height);
                chartGraphics = Graphics.FromImage(chartBuffer);
                chartGraphics.SmoothingMode = SmoothingMode.AntiAlias;
                chartGraphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

                isChartDirty = true;
            }
        }

        private void RemoveCityCountControls()
        {
        }

        private void InitializeMapBuffer()
        {
            if (panelMap.Width > 0 && panelMap.Height > 0)
            {
                lock (drawLock)
                {
                    mapBuffer?.Dispose();
                    mapGraphics?.Dispose();

                    mapBuffer = new Bitmap(panelMap.Width, panelMap.Height);
                    mapGraphics = Graphics.FromImage(mapBuffer);
                    mapGraphics.SmoothingMode = SmoothingMode.AntiAlias;
                    mapGraphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                }
                isDirty = true;
            }
        }

        private void PanelMap_Resize(object sender, EventArgs e)
        {
            InitializeMapBuffer();
            ForceRedraw();
        }

        private void DisplayInitialInfo()
        {
            txtInfo.Clear();
            txtInfo.AppendText("遗传算法解决带约束的多人旅行商问题(m-TSP)\n");
            txtInfo.AppendText("==========================================\n\n");
            txtInfo.AppendText("问题规模：\n");
            txtInfo.AppendText("  - 骑手数量: 5 (能力各不相同)\n");
            txtInfo.AppendText("  - 配送点数量: 30 (包含重量和体积信息)\n");
            txtInfo.AppendText("  - 仓库位置: 地图中心\n\n");
            txtInfo.AppendText("约束条件：\n");
            txtInfo.AppendText("  - 载重约束: 每个骑手有最大载重量限制\n");
            txtInfo.AppendText("  - 体积约束: 每个骑手有最大载货体积限制\n");
            txtInfo.AppendText("  - 速度差异: 不同骑手速度不同\n\n");
            txtInfo.AppendText("优化目标：\n");
            txtInfo.AppendText("  - 主要目标: 最小化最长完成时间\n");
            txtInfo.AppendText("  - 次要目标: 平衡各骑手工作负载\n");
            txtInfo.AppendText("  - 约束目标: 满足容量限制\n\n");
            txtInfo.AppendText("使用说明：\n");
            txtInfo.AppendText("1. 点击'开始计算'运行遗传算法\n");
            txtInfo.AppendText("2. 算法将在后台运行，左侧实时显示路径优化过程\n");
            txtInfo.AppendText("3. 算法完成后可导出详细结果到TXT文件\n");
            txtInfo.AppendText("4. 点击'刷新视图'可强制刷新地图显示\n\n");
            txtInfo.AppendText("算法参数：\n");
            txtInfo.AppendText("  - 种群大小: 100\n");
            txtInfo.AppendText("  - 最大代数: 1000\n");
            txtInfo.AppendText("  - 变异率: 5%\n");
            txtInfo.AppendText("  - 交叉率: 80%\n");
            txtInfo.AppendText("  - 精英率: 10%\n");
            txtInfo.AppendText("  - 停滞检测: 100代\n\n");
            txtInfo.AppendText("等待开始计算...\n");
        }

        #region 事件处理方法

        private void BtnStart_Click(object sender, EventArgs e)
        {
            StartAlgorithm();
        }

        private void BtnExport_Click(object sender, EventArgs e)
        {
            ExportResults();
        }

        private void BtnRefresh_Click(object sender, EventArgs e)
        {
            ForceRedraw();
            isChartDirty = true;
            panelData.Invalidate();
            txtInfo.AppendText($"{DateTime.Now:HH:mm:ss} - 手动刷新视图\n");
        }

        private void PanelMap_Paint(object sender, PaintEventArgs e)
        {
            lock (drawLock)
            {
                if (isDirty && mapBuffer != null)
                {
                    DrawMapToBuffer();
                    isDirty = false;
                }

                if (mapBuffer != null)
                {
                    e.Graphics.DrawImage(mapBuffer, 0, 0);
                }
            }
        }

        private void AnimationTimer_Tick(object sender, EventArgs e)
        {
            if (isRunning)
            {
                isDirty = true;
                panelMap.Invalidate();
            }
        }

        #endregion

        #region 核心算法方法

        private void StartAlgorithm()
        {
            if (isRunning)
            {
                MessageBox.Show("算法正在运行中，请稍候...", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            isRunning = true;
            currentGeneration = 0;

            // 清空图表数据
            chartData.Clear();
            isChartDirty = true;

            // 清空地图和缓存
            InitializeMapBuffer();

            // 更新UI状态
            btnStart.Enabled = false;
            btnExport.Enabled = false;
            btnRefresh.Enabled = false;
            progressBar.Value = 0;
            progressBar.Maximum = 100;

            // 清空信息框
            txtInfo.Clear();
            txtInfo.AppendText($"{DateTime.Now:HH:mm:ss} - 开始计算带约束的多人TSP问题\n");
            txtInfo.AppendText("生成问题实例...\n");

            // 强制刷新UI
            Application.DoEvents();

            try
            {
                // 创建mTSP问题实例（包含订单和骑手）
                mTSPProblem = new mTSPProblem();

                // 创建距离矩阵（包含仓库和所有配送点）
                var allCities = new List<City> { mTSPProblem.Warehouse };
                allCities.AddRange(mTSPProblem.DeliveryPoints);
                var distanceMatrix = new DistanceMatrix(allCities);

                txtInfo.AppendText($"仓库位置: ({mTSPProblem.Warehouse.X:F1}, {mTSPProblem.Warehouse.Y:F1})\n");
                txtInfo.AppendText($"骑手数量: {mTSPProblem.Riders.Count}\n");
                txtInfo.AppendText($"订单数量: {mTSPProblem.DeliveryCount}\n");
                txtInfo.AppendText($"订单总重量: {mTSPProblem.TotalOrderWeight:F1}kg\n");
                txtInfo.AppendText($"订单总体积: {mTSPProblem.TotalOrderVolume:F2}m³\n");

                // 显示骑手信息
                txtInfo.AppendText("\n骑手能力:\n");
                foreach (var rider in mTSPProblem.Riders)
                {
                    txtInfo.AppendText($"  {rider.Name}: 载重{rider.MaxWeight:F1}kg, 体积{rider.MaxVolume:F2}m³, 速度系数{rider.SpeedFactor:F1}\n");
                }

                // 显示容量利用率
                double totalCapacityWeight = mTSPProblem.Riders.Sum(r => r.MaxWeight);
                double totalCapacityVolume = mTSPProblem.Riders.Sum(r => r.MaxVolume);
                txtInfo.AppendText($"\n容量利用率: 重量{mTSPProblem.TotalOrderWeight / totalCapacityWeight:P0}, 体积{mTSPProblem.TotalOrderVolume / totalCapacityVolume:P0}\n");

                // 创建遗传算法
                mTSPGA = new mTSPGeneticAlgorithm(
                    distanceMatrix,
                    mTSPProblem.Warehouse,
                    mTSPProblem.DeliveryPoints,
                    mTSPProblem.Riders);

                // 使用优化的参数
                mTSPGA.PopulationSize = 150;
                mTSPGA.MaxGenerations = 800;
                mTSPGA.MutationRate = 0.15;
                mTSPGA.CrossoverRate = 0.7;
                mTSPGA.EliteRate = 0.05;
                mTSPGA.StagnationLimit = 100;
                mTSPGA.WeightPenaltyFactor = 50;
                mTSPGA.VolumePenaltyFactor = 100;

                // 获取坐标范围
                distanceMatrix.GetCoordinateRange(out mapMinX, out mapMaxX, out mapMinY, out mapMaxY);

                txtInfo.AppendText("\n算法参数设置:\n");
                txtInfo.AppendText($"  种群大小: {mTSPGA.PopulationSize}\n");
                txtInfo.AppendText($"  最大代数: {mTSPGA.MaxGenerations}\n");
                txtInfo.AppendText($"  变异率: {mTSPGA.MutationRate:P}\n");
                txtInfo.AppendText($"  交叉率: {mTSPGA.CrossoverRate:P}\n");
                txtInfo.AppendText($"  精英率: {mTSPGA.EliteRate:P}\n");
                txtInfo.AppendText($"  停滞检测: {mTSPGA.StagnationLimit} 代\n");
                txtInfo.AppendText($"  坐标范围: X[{mapMinX:F0}-{mapMaxX:F0}], Y[{mapMinY:F0}-{mapMaxY:F0}]\n\n");

                // 使用BackgroundWorker在后台运行算法
                BackgroundWorker worker = new BackgroundWorker();
                worker.WorkerReportsProgress = true;
                worker.WorkerSupportsCancellation = false;

                worker.DoWork += (s, args) =>
                {
                    // 初始化种群
                    mTSPGA.InitializePopulation();

                    // 报告初始状态
                    worker.ReportProgress(0, 0); // 第0代

                    // 运行遗传算法
                    for (int gen = 1; gen <= mTSPGA.MaxGenerations; gen++)
                    {
                        mTSPGA.RunGeneration(gen);

                        // 每5代报告一次进度（更频繁的更新）
                        if (gen % 5 == 0 || gen == mTSPGA.MaxGenerations || gen <= 20)
                        {
                            int progress = (int)((gen * 100.0) / mTSPGA.MaxGenerations);
                            worker.ReportProgress(Math.Min(progress, 100), gen);
                        }

                        // 检查是否停滞
                        if (mTSPGA.CheckStagnation())
                        {
                            Console.WriteLine($"算法在第 {gen} 代停滞，提前终止");
                            worker.ReportProgress(100, gen);
                            break;
                        }

                        // 每50代强制GC回收一次内存
                        if (gen % 50 == 0)
                        {
                            GC.Collect();
                            GC.WaitForPendingFinalizers();
                        }
                    }
                };

                worker.ProgressChanged += (s, args) =>
                {
                    // 更新进度条
                    progressBar.Value = Math.Min(args.ProgressPercentage, 100);

                    // 更新当前代数
                    currentGeneration = (int)args.UserState;

                    // 每5代或最后一代更新图表数据
                    if (mTSPGA != null && mTSPGA.History.Count > 0 &&
                        (currentGeneration % CHART_UPDATE_INTERVAL == 0 ||
                         currentGeneration == mTSPGA.MaxGenerations ||
                         currentGeneration == 1))
                    {
                        // 获取最新记录
                        int index = Math.Min(currentGeneration, mTSPGA.History.Count - 1);
                        var record = mTSPGA.History[index];

                        // 添加到图表数据
                        chartData.Add(record);

                        // 如果数据太多，只保留最近200个点
                        if (chartData.Count > 200)
                        {
                            chartData = chartData.Skip(chartData.Count - 200).ToList();
                        }

                        // 标记图表需要重绘
                        isChartDirty = true;
                        panelData.Invalidate();
                    }

                    // 标记需要重绘
                    isDirty = true;

                    // 显示当前结果
                    if (mTSPGA.History.Count > 0)
                    {
                        int index = Math.Min(currentGeneration, mTSPGA.History.Count - 1);
                        var record = mTSPGA.History[index];

                        string genStr = currentGeneration.ToString("D3");
                        string bestDistStr = record.BestDistance.ToString("F2");
                        string avgDistStr = record.AverageDistance.ToString("F2");
                        string feasibleStr = record.FeasibleCount > 0 ? $"{record.FeasibleCount}个可行" : "无可行解";
                        string avgOrdersStr = record.AverageOrdersPerRider.ToString("F1");

                        txtInfo.AppendText($"代数 {genStr}: 最长距离={bestDistStr}, 平均={avgDistStr}, {feasibleStr}, 平均每骑手订单={avgOrdersStr}\n");

                        // 保持滚动到最新
                        txtInfo.SelectionStart = txtInfo.TextLength;
                        txtInfo.ScrollToCaret();
                    }

                    // 强制重绘
                    panelMap.Invalidate();

                    // 处理UI消息，防止卡住
                    Application.DoEvents();
                };

                worker.RunWorkerCompleted += (s, args) =>
                {
                    isRunning = false;
                    animationTimer.Stop();

                    // 更新UI状态
                    btnStart.Enabled = true;
                    btnExport.Enabled = true;
                    btnRefresh.Enabled = true;

                    // 强制更新图表
                    isChartDirty = true;
                    panelData.Invalidate();

                    // 显示最终结果
                    txtInfo.AppendText("\n" + new string('=', 60) + "\n");
                    txtInfo.AppendText("计算完成！\n");

                    if (mTSPGA.BestRoute != null)
                    {
                        txtInfo.AppendText($"最终最长路径距离: {mTSPGA.BestRoute.MaxRouteDistance:F2}\n");
                        txtInfo.AppendText($"最终总路径距离: {mTSPGA.BestRoute.TotalDistance:F2}\n");
                        txtInfo.AppendText($"可行性: {(mTSPGA.BestRoute.IsFeasible ? "可行" : "不可行")}\n");
                        txtInfo.AppendText($"约束惩罚值: {mTSPGA.BestRoute.ConstraintPenalty:F2}\n");
                        txtInfo.AppendText($"负载平衡分: {mTSPGA.BestRoute.BalanceScore:F3}\n");
                        txtInfo.AppendText($"总迭代次数: {mTSPGA.History.Count}\n");

                        // 显示每个骑手的路径信息
                        txtInfo.AppendText("\n各骑手路径信息:\n");
                        for (int i = 0; i < mTSPGA.BestRoute.Riders.Count; i++)
                        {
                            var rider = mTSPGA.BestRoute.Riders[i];
                            double routeDistance = CalculateRiderDistance(rider, mTSPGA, mTSPProblem.Warehouse);
                            double effectiveTime = routeDistance / rider.SpeedFactor;

                            txtInfo.AppendText($"  骑手{i + 1} ({rider.Name}): {rider.AssignedOrders.Count}个订单, " +
                                             $"距离={routeDistance:F2}, " +
                                             $"时间={effectiveTime:F2}, " +
                                             $"负载{rider.CurrentWeight:F1}/{rider.MaxWeight:F1}kg ({rider.GetWeightUtilization():P0})\n");
                        }

                        // 获取可行性统计
                        var (feasible, infeasible) = mTSPGA.GetFeasibilityStats();
                        txtInfo.AppendText($"\n最终种群统计: {feasible}个可行解, {infeasible}个不可行解\n");

                        if (mTSPGA.History.Count > 0)
                        {
                            // 获取初始距离
                            double initialDistance = 0;
                            foreach (var record in mTSPGA.History)
                            {
                                if (record.BestDistance > 0)
                                {
                                    initialDistance = record.BestDistance;
                                    break;
                                }
                            }

                            double finalDistance = mTSPGA.BestRoute.MaxRouteDistance;

                            txtInfo.AppendText($"\n初始最长距离: {initialDistance:F2}\n");

                            if (initialDistance > 0)
                            {
                                double improvement = (initialDistance - finalDistance) / initialDistance * 100;
                                txtInfo.AppendText($"优化比例: {improvement:F2}%\n");

                                MessageBox.Show($"计算完成！\n" +
                                              $"最长路径距离: {finalDistance:F2}\n" +
                                              $"总路径距离: {mTSPGA.BestRoute.TotalDistance:F2}\n" +
                                              $"可行性: {(mTSPGA.BestRoute.IsFeasible ? "可行" : "不可行")}\n" +
                                              $"平均每骑手订单数: {mTSPGA.BestRoute.Riders.Average(r => r.AssignedOrders.Count):F1}\n" +
                                              $"迭代次数: {mTSPGA.History.Count}\n" +
                                              $"优化比例: {improvement:F2}%",
                                              "完成", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            }
                        }
                    }

                    txtInfo.AppendText("\n");
                    txtInfo.AppendText("提示：\n");
                    txtInfo.AppendText("1. 点击'导出结果'可保存详细数据\n");
                    txtInfo.AppendText("2. 点击'刷新视图'可重新绘制地图\n");
                    txtInfo.AppendText("3. 再次点击'开始计算'进行新一轮优化\n\n");

                    isDirty = true;
                    panelMap.Invalidate();
                };

                txtInfo.AppendText("开始遗传算法迭代...\n");
                txtInfo.AppendText(new string('-', 50) + "\n");

                animationTimer.Start();
                worker.RunWorkerAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"算法启动失败: {ex.Message}\n\n{ex.StackTrace}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);

                btnStart.Enabled = true;
                btnRefresh.Enabled = true;
                isRunning = false;
            }
        }

        // 添加绘制图表的方法
        private void DrawChartToBuffer()
        {
            if (chartGraphics == null || chartBuffer == null) return;

            try
            {
                // 清空缓冲区
                chartGraphics.Clear(Color.White);

                // 如果没有数据，显示提示
                if (chartData.Count == 0)
                {
                    DrawNoChartDataMessage(chartGraphics);
                    return;
                }

                // 绘制图表
                DrawChart(chartGraphics);
            }
            catch (Exception ex)
            {
                chartGraphics.Clear(Color.LightGray);
                chartGraphics.DrawString($"图表错误: {ex.Message}",
                    new Font("Arial", 10, FontStyle.Bold),
                    Brushes.Red, 10, 10);
            }
        }

        private void DrawNoChartDataMessage(Graphics g)
        {
            string message = "暂无数据\n算法运行中将显示收敛曲线";
            Font messageFont = new Font("Arial", 12, FontStyle.Bold);
            SizeF messageSize = g.MeasureString(message, messageFont);

            float x = (panelData.Width - messageSize.Width) / 2;
            float y = (panelData.Height - messageSize.Height) / 2;

            g.DrawString(message, messageFont, Brushes.Gray, x, y);
        }

        private void DrawChart(Graphics g)
        {
            // 设置边距和绘图区域
            const int MARGIN_LEFT = 70;
            const int MARGIN_RIGHT = 70;
            const int MARGIN_TOP = 40;
            const int MARGIN_BOTTOM = 50;

            int chartWidth = panelData.Width - MARGIN_LEFT - MARGIN_RIGHT;
            int chartHeight = panelData.Height - MARGIN_TOP - MARGIN_BOTTOM;

            if (chartWidth <= 0 || chartHeight <= 0) return;

            // 获取数据范围
            double minGen = chartData.Min(d => d.Generation);
            double maxGen = chartData.Max(d => d.Generation);
            double minFitness = chartData.Min(d => d.BestFitness);
            double maxFitness = chartData.Max(d => d.BestFitness);
            double minDistance = chartData.Min(d => d.TotalDistance);
            double maxDistance = chartData.Max(d => d.TotalDistance);

            // 确保范围有效
            if (maxGen - minGen == 0) maxGen = minGen + 1;
            if (maxFitness - minFitness == 0) maxFitness = minFitness + 1;
            if (maxDistance - minDistance == 0) maxDistance = minDistance + 1;

            // 添加一些边距以更好显示
            maxFitness *= 1.1;
            maxDistance *= 1.1;
            minFitness = Math.Max(0, minFitness * 0.9);
            minDistance = Math.Max(0, minDistance * 0.9);

            // 绘制网格和坐标轴
            DrawChartGridAndAxes(g, MARGIN_LEFT, MARGIN_TOP, chartWidth, chartHeight,
                minGen, maxGen, minFitness, maxFitness, minDistance, maxDistance);

            // 转换函数
            float XToScreen(double x) => MARGIN_LEFT + (float)((x - minGen) * chartWidth / (maxGen - minGen));
            float FitnessToScreen(double fitness) => MARGIN_TOP + chartHeight - (float)((fitness - minFitness) * chartHeight / (maxFitness - minFitness));
            float DistanceToScreen(double distance) => MARGIN_TOP + chartHeight - (float)((distance - minDistance) * chartHeight / (maxDistance - minDistance));

            // 绘制适应度曲线（左侧Y轴）
            if (chartData.Count >= 2)
            {
                using (Pen fitnessPen = new Pen(Color.Blue, 2f))
                {
                    fitnessPen.LineJoin = LineJoin.Round;

                    for (int i = 0; i < chartData.Count - 1; i++)
                    {
                        float x1 = XToScreen(chartData[i].Generation);
                        float y1 = FitnessToScreen(chartData[i].BestFitness);
                        float x2 = XToScreen(chartData[i + 1].Generation);
                        float y2 = FitnessToScreen(chartData[i + 1].BestFitness);

                        g.DrawLine(fitnessPen, x1, y1, x2, y2);
                    }

                    // 每隔一定点绘制数据点
                    for (int i = 0; i < chartData.Count; i += Math.Max(1, chartData.Count / 20))
                    {
                        float x = XToScreen(chartData[i].Generation);
                        float y = FitnessToScreen(chartData[i].BestFitness);

                        // 绘制点
                        g.FillEllipse(Brushes.Blue, x - 3, y - 3, 6, 6);
                        g.DrawEllipse(Pens.DarkBlue, x - 3, y - 3, 6, 6);

                        // 每10个点或最后一个点显示数值
                        if (i % 10 == 0 || i == chartData.Count - 1)
                        {
                            string label = $"{chartData[i].BestFitness:E2}";
                            SizeF labelSize = g.MeasureString(label, SystemFonts.DefaultFont);
                            g.DrawString(label, SystemFonts.DefaultFont, Brushes.Blue,
                                x - labelSize.Width / 2, y - labelSize.Height - 5);
                        }
                    }
                }
            }

            // 绘制总距离曲线（右侧Y轴）
            if (chartData.Count >= 2)
            {
                using (Pen distancePen = new Pen(Color.Red, 2f))
                {
                    distancePen.DashStyle = DashStyle.Dash;
                    distancePen.LineJoin = LineJoin.Round;

                    for (int i = 0; i < chartData.Count - 1; i++)
                    {
                        float x1 = XToScreen(chartData[i].Generation);
                        float y1 = DistanceToScreen(chartData[i].TotalDistance);
                        float x2 = XToScreen(chartData[i + 1].Generation);
                        float y2 = DistanceToScreen(chartData[i + 1].TotalDistance);

                        g.DrawLine(distancePen, x1, y1, x2, y2);
                    }

                    // 每隔一定点绘制数据点
                    for (int i = 0; i < chartData.Count; i += Math.Max(1, chartData.Count / 20))
                    {
                        float x = XToScreen(chartData[i].Generation);
                        float y = DistanceToScreen(chartData[i].TotalDistance);

                        // 绘制点
                        g.FillEllipse(Brushes.Red, x - 3, y - 3, 6, 6);
                        g.DrawEllipse(Pens.DarkRed, x - 3, y - 3, 6, 6);

                        // 每10个点或最后一个点显示数值
                        if (i % 10 == 0 || i == chartData.Count - 1)
                        {
                            string label = $"{chartData[i].TotalDistance:F0}";
                            SizeF labelSize = g.MeasureString(label, SystemFonts.DefaultFont);
                            g.DrawString(label, SystemFonts.DefaultFont, Brushes.Red,
                                x + 5, y - labelSize.Height / 2);
                        }
                    }
                }
            }

            // 绘制图例
            DrawChartLegend(g, MARGIN_LEFT, MARGIN_TOP);
        }

        private void DrawChartGridAndAxes(Graphics g, int left, int top, int width, int height,
            double minGen, double maxGen, double minFitness, double maxFitness, double minDistance, double maxDistance)
        {
            using (Pen axisPen = new Pen(Color.Black, 2))
            using (Pen gridPen = new Pen(Color.FromArgb(240, 240, 240), 1))
            using (Font axisFont = new Font("Arial", 9))
            {
                // 绘制外框
                g.DrawRectangle(Pens.Black, left, top, width, height);

                // 绘制网格线
                int xGridLines = 10;
                int yGridLines = 8;

                // X轴网格
                for (int i = 1; i < xGridLines; i++)
                {
                    float x = left + (width * i) / xGridLines;
                    g.DrawLine(gridPen, x, top, x, top + height);
                }

                // Y轴网格
                for (int i = 1; i < yGridLines; i++)
                {
                    float y = top + (height * i) / yGridLines;
                    g.DrawLine(gridPen, left, y, left + width, y);
                }

                // X轴标签
                for (int i = 0; i <= xGridLines; i++)
                {
                    float x = left + (width * i) / xGridLines;
                    double value = minGen + (maxGen - minGen) * i / xGridLines;

                    // 刻度线
                    g.DrawLine(axisPen, x, top + height, x, top + height + 5);

                    // 标签
                    string label = ((int)value).ToString();
                    SizeF labelSize = g.MeasureString(label, axisFont);
                    g.DrawString(label, axisFont, Brushes.Black,
                        x - labelSize.Width / 2, top + height + 8);
                }

                // Y轴标签（左侧 - 适应度）
                for (int i = 0; i <= yGridLines; i++)
                {
                    float y = top + height - (height * i) / yGridLines;
                    double value = minFitness + (maxFitness - minFitness) * i / yGridLines;

                    // 刻度线
                    g.DrawLine(axisPen, left - 5, y, left, y);

                    // 标签
                    string label = value.ToString("E1");
                    SizeF labelSize = g.MeasureString(label, axisFont);
                    g.DrawString(label, axisFont, Brushes.Blue,
                        left - labelSize.Width - 8, y - labelSize.Height / 2);
                }

                // Y轴标签（右侧 - 总距离）
                for (int i = 0; i <= yGridLines; i++)
                {
                    float y = top + height - (height * i) / yGridLines;
                    double value = minDistance + (maxDistance - minDistance) * i / yGridLines;

                    // 刻度线
                    g.DrawLine(axisPen, left + width, y, left + width + 5, y);

                    // 标签
                    string label = ((int)value).ToString();
                    SizeF labelSize = g.MeasureString(label, axisFont);
                    g.DrawString(label, axisFont, Brushes.Red,
                        left + width + 8, y - labelSize.Height / 2);
                }

                // 轴标题
                using (Font titleFont = new Font("Arial", 10, FontStyle.Bold))
                {
                    // X轴标题
                    string xTitle = "代数 (Generation)";
                    SizeF xTitleSize = g.MeasureString(xTitle, titleFont);
                    g.DrawString(xTitle, titleFont, Brushes.Black,
                        left + (width - xTitleSize.Width) / 2, top + height + 30);

                    // Y轴标题（左侧）
                    string yLeftTitle = "适应度 (Fitness)";
                    SizeF yLeftTitleSize = g.MeasureString(yLeftTitle, titleFont);

                    // 旋转-90度绘制
                    g.TranslateTransform(left - 40, top + height / 2);
                    g.RotateTransform(-90);
                    g.DrawString(yLeftTitle, titleFont, Brushes.Blue, 0, 0);
                    g.ResetTransform();

                    // Y轴标题（右侧）
                    string yRightTitle = "总距离 (Total Distance)";
                    SizeF yRightTitleSize = g.MeasureString(yRightTitle, titleFont);

                    g.TranslateTransform(left + width + 40, top + height / 2);
                    g.RotateTransform(90);
                    g.DrawString(yRightTitle, titleFont, Brushes.Red, 0, 0);
                    g.ResetTransform();
                }
            }
        }

        private void DrawChartLegend(Graphics g, int left, int top)
        {
            int legendX = left + 10;
            int legendY = top + 10;
            int legendWidth = 180;
            int legendHeight = 60;

            using (Brush bgBrush = new SolidBrush(Color.FromArgb(220, 255, 255, 255)))
            using (Pen borderPen = new Pen(Color.FromArgb(180, 100, 100, 100), 1))
            {
                g.FillRectangle(bgBrush, legendX, legendY, legendWidth, legendHeight);
                g.DrawRectangle(borderPen, legendX, legendY, legendWidth, legendHeight);
            }

            using (Font legendFont = new Font("Arial", 9, FontStyle.Bold))
            {
                // 标题
                g.DrawString("收敛曲线图例", legendFont, Brushes.Black, legendX + 5, legendY + 5);

                // 适应度曲线
                g.DrawLine(new Pen(Color.Blue, 2), legendX + 10, legendY + 30, legendX + 40, legendY + 30);
                g.FillEllipse(Brushes.Blue, legendX + 25 - 3, legendY + 30 - 3, 6, 6);
                g.DrawString("适应度 (Fitness)", SystemFonts.DefaultFont, Brushes.Blue, legendX + 45, legendY + 25);

                // 总距离曲线
                g.DrawLine(new Pen(Color.Red, 2) { DashStyle = DashStyle.Dash },
                    legendX + 10, legendY + 45, legendX + 40, legendY + 45);
                g.FillEllipse(Brushes.Red, legendX + 25 - 3, legendY + 45 - 3, 6, 6);
                g.DrawString("总距离 (Total Distance)", SystemFonts.DefaultFont, Brushes.Red, legendX + 45, legendY + 40);
            }
        }

        // 添加panelData的Paint事件处理器
        private void PanelData_Paint(object sender, PaintEventArgs e)
        {
            lock (drawLock)
            {
                if (isChartDirty && chartBuffer != null)
                {
                    DrawChartToBuffer();
                    isChartDirty = false;
                }

                if (chartBuffer != null)
                {
                    e.Graphics.DrawImage(chartBuffer, 0, 0);
                }
            }
        }

        // 添加panelData的Resize事件处理器
        private void PanelData_Resize(object sender, EventArgs e)
        {
            InitializeChartBuffer();
            isChartDirty = true;
            panelData.Invalidate();
        }

        private double CalculateRiderDistance(Rider rider, mTSPGeneticAlgorithm ga, City warehouse)
        {
            if (rider.AssignedOrders.Count == 0) return 0;

            double distance = 0;

            // 仓库 -> 第一个配送点
            distance += ga.DistanceMatrix.GetDistance(warehouse, rider.AssignedOrders[0]);

            // 配送点之间
            for (int i = 0; i < rider.AssignedOrders.Count - 1; i++)
            {
                distance += ga.DistanceMatrix.GetDistance(rider.AssignedOrders[i], rider.AssignedOrders[i + 1]);
            }

            // 最后一个配送点 -> 仓库
            distance += ga.DistanceMatrix.GetDistance(rider.AssignedOrders[rider.AssignedOrders.Count - 1], warehouse);

            return distance;
        }

        private void ExportResults()
        {
            if (mTSPGA == null)
            {
                MessageBox.Show("请先运行算法生成结果", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            SaveFileDialog saveDialog = new SaveFileDialog
            {
                Filter = "文本文件 (*.txt)|*.txt|所有文件 (*.*)|*.*",
                Title = "保存计算结果",
                FileName = $"mTSP_Result_{DateTime.Now:yyyyMMdd_HHmmss}.txt",
                DefaultExt = "txt",
                AddExtension = true
            };

            if (saveDialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    txtInfo.AppendText($"{DateTime.Now:HH:mm:ss} - 正在导出结果，请稍候...\n");
                    Application.DoEvents();

                    ExportResultsToTxt(saveDialog.FileName);

                    txtInfo.AppendText($"{DateTime.Now:HH:mm:ss} - 结果已导出到:\n");
                    txtInfo.AppendText($"  {saveDialog.FileName}\n\n");

                    MessageBox.Show($"结果导出成功！\n\n文件: {Path.GetFileName(saveDialog.FileName)}",
                                  "导出成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"导出失败: {ex.Message}", "错误",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void ExportResultsToTxt(string filePath)
        {
            try
            {
                var sb = new StringBuilder();

                // 标题
                sb.AppendLine("遗传算法解决带约束的多人旅行商问题(m-TSP) - 计算结果");
                sb.AppendLine(new string('=', 80));
                sb.AppendLine($"生成时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                sb.AppendLine();

                // 问题基本信息
                sb.AppendLine("一、问题基本信息");
                sb.AppendLine(new string('-', 80));
                sb.AppendLine($"骑手数量: {mTSPProblem.Riders.Count}");
                sb.AppendLine($"订单数量: {mTSPProblem.DeliveryPoints.Count}");
                sb.AppendLine($"仓库位置: ({mTSPProblem.Warehouse.X:F2}, {mTSPProblem.Warehouse.Y:F2})");
                sb.AppendLine($"订单总重量: {mTSPProblem.TotalOrderWeight:F1}kg");
                sb.AppendLine($"订单总体积: {mTSPProblem.TotalOrderVolume:F2}m³");
                sb.AppendLine();

                // 骑手能力表
                sb.AppendLine("二、骑手能力配置");
                sb.AppendLine(new string('-', 80));
                sb.AppendLine(string.Format("{0,-10}{1,-12}{2,-12}{3,-12}", "骑手", "最大载重(kg)", "最大体积(m³)", "速度系数"));
                sb.AppendLine(new string('-', 80));
                foreach (var rider in mTSPProblem.Riders)
                {
                    sb.AppendLine(string.Format("{0,-10}{1,-12:F1}{2,-12:F2}{3,-12:F1}",
                        rider.Name, rider.MaxWeight, rider.MaxVolume, rider.SpeedFactor));
                }
                sb.AppendLine();

                // 订单信息表
                sb.AppendLine("三、订单详情表");
                sb.AppendLine(new string('-', 80));
                sb.AppendLine(string.Format("{0,-8}{1,-15}{2,-15}{3,-15}{4,-12}{5,-12}",
                    "编号", "名称", "X坐标", "Y坐标", "重量(kg)", "体积(m³)"));
                sb.AppendLine(new string('-', 80));

                foreach (var order in mTSPProblem.DeliveryPoints)
                {
                    sb.AppendLine(string.Format("{0,-8}{1,-15}{2,-15:F2}{3,-15:F2}{4,-12:F1}{5,-12:F2}",
                        order.Id, order.Name, order.X, order.Y, order.Weight, order.Volume));
                }
                sb.AppendLine();

                // 最优路径信息
                sb.AppendLine("四、最优路径分配方案");
                sb.AppendLine(new string('-', 80));

                if (mTSPGA.BestRoute != null)
                {
                    sb.AppendLine($"方案可行性: {(mTSPGA.BestRoute.IsFeasible ? "可行" : "不可行")}");
                    sb.AppendLine($"约束惩罚值: {mTSPGA.BestRoute.ConstraintPenalty:F2}");
                    sb.AppendLine($"负载平衡分: {mTSPGA.BestRoute.BalanceScore:F3}");
                    sb.AppendLine($"最长路径距离: {mTSPGA.BestRoute.MaxRouteDistance:F2}");
                    sb.AppendLine($"总路径距离: {mTSPGA.BestRoute.TotalDistance:F2}");
                    sb.AppendLine($"适应度值: {mTSPGA.BestRoute.Fitness:E4}");
                    sb.AppendLine();

                    for (int i = 0; i < mTSPGA.BestRoute.Riders.Count; i++)
                    {
                        var rider = mTSPGA.BestRoute.Riders[i];
                        double routeDistance = CalculateRiderDistance(rider, mTSPGA, mTSPProblem.Warehouse);
                        double effectiveTime = routeDistance / rider.SpeedFactor; // 考虑速度差异

                        sb.AppendLine($"骑手{i + 1} ({rider.Name}) - 配送时间: {effectiveTime:F2}, 距离: {routeDistance:F2}");
                        sb.AppendLine($"  载重使用: {rider.CurrentWeight:F1}/{rider.MaxWeight:F1}kg ({rider.GetWeightUtilization():P0})");
                        sb.AppendLine($"  体积使用: {rider.CurrentVolume:F2}/{rider.MaxVolume:F2}m³ ({rider.GetVolumeUtilization():P0})");
                        sb.AppendLine($"  订单数量: {rider.AssignedOrders.Count}");

                        sb.Append("  配送顺序: 仓库 -> ");
                        for (int j = 0; j < rider.AssignedOrders.Count; j++)
                        {
                            sb.Append($"{rider.AssignedOrders[j].Id}");
                            if (j < rider.AssignedOrders.Count - 1)
                                sb.Append(" -> ");
                        }
                        sb.AppendLine(" -> 仓库");

                        sb.AppendLine("  详细路径:");
                        double cumulative = 0;

                        // 仓库 -> 第一个配送点
                        if (rider.AssignedOrders.Count > 0)
                        {
                            double dist = mTSPGA.DistanceMatrix.GetDistance(mTSPProblem.Warehouse, rider.AssignedOrders[0]);
                            cumulative += dist;
                            sb.AppendLine($"    仓库 -> {rider.AssignedOrders[0].Id}: {dist:F2} (累计: {cumulative:F2})");

                            // 配送点之间
                            for (int j = 0; j < rider.AssignedOrders.Count - 1; j++)
                            {
                                dist = mTSPGA.DistanceMatrix.GetDistance(rider.AssignedOrders[j], rider.AssignedOrders[j + 1]);
                                cumulative += dist;
                                sb.AppendLine($"    {rider.AssignedOrders[j].Id} -> {rider.AssignedOrders[j + 1].Id}: {dist:F2} (累计: {cumulative:F2})");
                            }

                            // 最后一个配送点 -> 仓库
                            dist = mTSPGA.DistanceMatrix.GetDistance(rider.AssignedOrders[rider.AssignedOrders.Count - 1], mTSPProblem.Warehouse);
                            cumulative += dist;
                            sb.AppendLine($"    {rider.AssignedOrders[rider.AssignedOrders.Count - 1].Id} -> 仓库: {dist:F2} (累计: {cumulative:F2})");
                        }

                        sb.AppendLine($"  骑手总距离: {cumulative:F2}, 预计时间: {cumulative / rider.SpeedFactor:F2}");
                        sb.AppendLine();
                    }
                }

                // 算法历史数据
                if (mTSPGA.History != null && mTSPGA.History.Count > 0)
                {
                    sb.AppendLine("五、算法迭代历史（前50代）");
                    sb.AppendLine(new string('-', 80));
                    sb.AppendLine(string.Format("{0,-10}{1,-15}{2,-15}{3,-15}{4,-10}{5,-10}",
                        "代数", "最长距离", "平均距离", "最差距离", "可行解数", "改善率%"));
                    sb.AppendLine(new string('-', 80));

                    int displayCount = Math.Min(50, mTSPGA.History.Count);
                    for (int i = 0; i < displayCount; i++)
                    {
                        var record = mTSPGA.History[i];
                        double improvement = 0;

                        if (i > 0 && mTSPGA.History[i - 1].BestDistance > 0)
                        {
                            improvement = (mTSPGA.History[i - 1].BestDistance - record.BestDistance) /
                                          mTSPGA.History[i - 1].BestDistance * 100;
                        }

                        sb.AppendLine(string.Format("{0,-10}{1,-15:F2}{2,-15:F2}{3,-15:F2}{4,-10}{5,-10:F2}",
                            record.Generation, record.BestDistance, record.AverageDistance,
                            record.WorstDistance, record.FeasibleCount, improvement));
                    }

                    if (mTSPGA.History.Count > 500)
                    {
                        sb.AppendLine($"... 共 {mTSPGA.History.Count} 代，只显示前50代");
                    }
                }

                // 统计摘要
                sb.AppendLine();
                sb.AppendLine("六、统计摘要");
                sb.AppendLine(new string('-', 80));

                if (mTSPGA.History != null && mTSPGA.History.Count > 0)
                {
                    sb.AppendLine($"总迭代次数: {mTSPGA.History.Count}");

                    if (mTSPGA.BestRoute != null && mTSPGA.BestRoute.MaxRouteDistance > 0)
                    {
                        sb.AppendLine($"最终最长距离: {mTSPGA.BestRoute.MaxRouteDistance:F2}");
                        sb.AppendLine($"最终总距离: {mTSPGA.BestRoute.TotalDistance:F2}");
                        sb.AppendLine($"方案可行性: {(mTSPGA.BestRoute.IsFeasible ? "可行" : "不可行")}");

                        if (mTSPGA.History.Count > 0)
                        {
                            double initialDistance = 0;
                            foreach (var record in mTSPGA.History)
                            {
                                if (record.BestDistance > 0)
                                {
                                    initialDistance = record.BestDistance;
                                    break;
                                }
                            }

                            double finalDistance = mTSPGA.BestRoute.MaxRouteDistance;

                            sb.AppendLine($"初始最长距离: {initialDistance:F2}");

                            if (initialDistance > 0)
                            {
                                double improvement = (initialDistance - finalDistance) / initialDistance * 100;
                                sb.AppendLine($"改善比例: {improvement:F2}%");
                            }
                        }
                    }
                }

                sb.AppendLine($"计算完成时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");

                // 导出到文件
                File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);

                Console.WriteLine($"结果已导出到: {filePath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"导出结果失败: {ex.Message}");
                throw;
            }
        }

        private void ForceRedraw()
        {
            isDirty = true;
            panelMap.Invalidate();
        }

        #endregion

        #region 绘图方法

        private void DrawMapToBuffer()
        {
            if (mapGraphics == null || mapBuffer == null) return;

            try
            {
                // 清空缓冲区
                mapGraphics.Clear(Color.White);

                // 绘制网格背景
                DrawGridBackground(mapGraphics);

                // 绘制坐标轴
                DrawCoordinateAxes(mapGraphics);

                // 如果没有问题数据，显示提示信息
                if (mTSPProblem == null)
                {
                    DrawNoDataMessage(mapGraphics);
                    return;
                }

                // 计算坐标转换参数
                var allCities = new List<City> { mTSPProblem.Warehouse };
                allCities.AddRange(mTSPProblem.DeliveryPoints);

                // 转换城市坐标
                Dictionary<City, PointF> cityPoints = new Dictionary<City, PointF>();
                foreach (var city in allCities)
                {
                    float x = MARGIN + (float)((city.X - mapMinX) * (panelMap.Width - 2 * MARGIN) / (mapMaxX - mapMinX));
                    float y = panelMap.Height - MARGIN - (float)((city.Y - mapMinY) * (panelMap.Height - 2 * MARGIN) / (mapMaxY - mapMinY));
                    cityPoints[city] = new PointF(x, y);
                }

                // 绘制仓库（特殊显示）
                DrawWarehouse(mapGraphics, cityPoints);

                // 绘制配送点
                DrawDeliveryPoints(mapGraphics, cityPoints);

                // 绘制骑手路径（如果有最佳路径）
                if (mTSPGA?.BestRoute?.Riders != null)
                {
                    DrawRiderPaths(mapGraphics, cityPoints);
                }

                // 绘制图例和信息
                DrawLegend(mapGraphics);
                DrawInfoPanel(mapGraphics);
            }
            catch (Exception ex)
            {
                mapGraphics.Clear(Color.LightGray);
                mapGraphics.DrawString($"绘图错误: {ex.Message}",
                    new Font("Arial", 10, FontStyle.Bold),
                    Brushes.Red, 10, 10);
            }
        }

        private void DrawCoordinateAxes(Graphics g)
        {
            using (Pen axisPen = new Pen(Color.Black, 2))
            using (Pen gridPen = new Pen(Color.FromArgb(200, 200, 200), 1))
            using (Font axisFont = new Font("Arial", 9))
            {
                // 计算坐标轴原点位置
                int originX = MARGIN;
                int originY = panelMap.Height - MARGIN;
                int axisLengthX = panelMap.Width - 2 * MARGIN;
                int axisLengthY = panelMap.Height - 2 * MARGIN;

                // 绘制X轴
                g.DrawLine(axisPen, originX, originY, originX + axisLengthX, originY);

                // 绘制X轴箭头
                g.DrawLine(axisPen, originX + axisLengthX, originY,
                    originX + axisLengthX - 10, originY - 5);
                g.DrawLine(axisPen, originX + axisLengthX, originY,
                    originX + axisLengthX - 10, originY + 5);

                // 绘制Y轴
                g.DrawLine(axisPen, originX, originY, originX, originY - axisLengthY);

                // 绘制Y轴箭头
                g.DrawLine(axisPen, originX, originY - axisLengthY,
                    originX - 5, originY - axisLengthY + 10);
                g.DrawLine(axisPen, originX, originY - axisLengthY,
                    originX + 5, originY - axisLengthY + 10);

                // 绘制坐标轴标签
                g.DrawString("X", axisFont, Brushes.Black,
                    originX + axisLengthX + 5, originY - 15);
                g.DrawString("Y", axisFont, Brushes.Black,
                    originX - 20, originY - axisLengthY - 15);

                // 绘制刻度线和标签
                int tickCount = 10;
                float tickLength = 5;

                // X轴刻度
                for (int i = 0; i <= tickCount; i++)
                {
                    float x = originX + (axisLengthX * i) / tickCount;
                    double tickValue = mapMinX + (mapMaxX - mapMinX) * i / tickCount;

                    // 刻度线
                    g.DrawLine(axisPen, x, originY, x, originY + tickLength);

                    // 网格线
                    if (i > 0 && i < tickCount)
                    {
                        g.DrawLine(gridPen, x, originY, x, originY - axisLengthY);
                    }

                    // 刻度标签
                    string label = tickValue.ToString("F0");
                    SizeF labelSize = g.MeasureString(label, axisFont);
                    g.DrawString(label, axisFont, Brushes.Black,
                        x - labelSize.Width / 2, originY + tickLength + 2);
                }

                // Y轴刻度
                for (int i = 0; i <= tickCount; i++)
                {
                    float y = originY - (axisLengthY * i) / tickCount;
                    double tickValue = mapMinY + (mapMaxY - mapMinY) * i / tickCount;

                    // 刻度线
                    g.DrawLine(axisPen, originX, y, originX - tickLength, y);

                    // 网格线
                    if (i > 0 && i < tickCount)
                    {
                        g.DrawLine(gridPen, originX, y, originX + axisLengthX, y);
                    }

                    // 刻度标签
                    string label = tickValue.ToString("F0");
                    SizeF labelSize = g.MeasureString(label, axisFont);
                    g.DrawString(label, axisFont, Brushes.Black,
                        originX - tickLength - labelSize.Width - 2, y - labelSize.Height / 2);
                }
            }
        }

        private void DrawGridBackground(Graphics g)
        {
            using (Pen gridPen = new Pen(Color.FromArgb(240, 240, 240), 1))
            {
                int gridSize = 20;

                for (int x = 0; x < panelMap.Width; x += gridSize)
                {
                    g.DrawLine(gridPen, x, 0, x, panelMap.Height);
                }

                for (int y = 0; y < panelMap.Height; y += gridSize)
                {
                    g.DrawLine(gridPen, 0, y, panelMap.Width, y);
                }
            }
        }

        private void DrawNoDataMessage(Graphics g)
        {
            string message = "暂无数据\n请点击'开始计算'运行算法";
            Font messageFont = new Font("Arial", 14, FontStyle.Bold);
            SizeF messageSize = g.MeasureString(message, messageFont);

            float x = (panelMap.Width - messageSize.Width) / 2;
            float y = (panelMap.Height - messageSize.Height) / 2;

            g.DrawString(message, messageFont, Brushes.Gray, x, y);
        }

        private void DrawWarehouse(Graphics g, Dictionary<City, PointF> cityPoints)
        {
            if (!cityPoints.ContainsKey(mTSPProblem.Warehouse)) return;

            PointF point = cityPoints[mTSPProblem.Warehouse];

            // 用金色正方形表示仓库
            g.FillRectangle(Brushes.Gold, point.X - 12, point.Y - 12, 24, 24);
            g.DrawRectangle(Pens.Black, point.X - 12, point.Y - 12, 24, 24);

            // 绘制仓库图标
            g.DrawString("仓", new Font("Arial", 10, FontStyle.Bold),
                Brushes.Black, point.X - 8, point.Y - 10);

            // 绘制仓库标签
            g.DrawString("仓库", new Font("Arial", 9, FontStyle.Bold),
                Brushes.DarkGoldenrod, point.X - 15, point.Y - 30);
        }

        private void DrawDeliveryPoints(Graphics g, Dictionary<City, PointF> cityPoints)
        {
            using (Font cityFont = new Font("Arial", CITY_FONT_SIZE, FontStyle.Bold))
            {
                foreach (var city in mTSPProblem.DeliveryPoints)
                {
                    if (!cityPoints.ContainsKey(city)) continue;

                    PointF point = cityPoints[city];

                    // 根据订单大小绘制不同大小的点
                    double sizeFactor = Math.Sqrt(city.Weight * city.Volume) / 10.0;
                    int radius = (int)(CITY_RADIUS * (1 + Math.Min(sizeFactor, 1.5)));

                    // 绘制配送点
                    g.FillEllipse(Brushes.SteelBlue,
                        point.X - radius, point.Y - radius,
                        radius * 2, radius * 2);

                    g.DrawEllipse(Pens.Black,
                        point.X - radius, point.Y - radius,
                        radius * 2, radius * 2);

                    // 绘制配送点编号
                    string label = (city.Id + 1).ToString();
                    SizeF textSize = g.MeasureString(label, cityFont);
                    g.DrawString(label, cityFont, Brushes.White,
                        point.X - textSize.Width / 2,
                        point.Y - textSize.Height / 2);
                }
            }
        }

        private void DrawRiderPaths(Graphics g, Dictionary<City, PointF> cityPoints)
        {
            if (mTSPGA.BestRoute.Riders == null || !cityPoints.ContainsKey(mTSPProblem.Warehouse))
                return;

            PointF warehousePoint = cityPoints[mTSPProblem.Warehouse];

            for (int riderIndex = 0; riderIndex < mTSPGA.BestRoute.Riders.Count; riderIndex++)
            {
                var rider = mTSPGA.BestRoute.Riders[riderIndex];
                if (rider.AssignedOrders.Count == 0) continue;

                Color riderColor = mTSPRoute.GetRiderColorStatic(riderIndex);
                using (Pen pathPen = new Pen(riderColor, 2.5f))
                {
                    pathPen.DashStyle = DashStyle.Solid;
                    pathPen.LineJoin = LineJoin.Round;

                    // 绘制仓库 -> 第一个配送点
                    PointF firstPoint = cityPoints[rider.AssignedOrders[0]];
                    g.DrawLine(pathPen, warehousePoint, firstPoint);

                    // 绘制配送点之间的路径
                    for (int i = 0; i < rider.AssignedOrders.Count - 1; i++)
                    {
                        PointF p1 = cityPoints[rider.AssignedOrders[i]];
                        PointF p2 = cityPoints[rider.AssignedOrders[i + 1]];
                        g.DrawLine(pathPen, p1, p2);
                    }

                    // 绘制最后一个配送点 -> 仓库
                    PointF lastPoint = cityPoints[rider.AssignedOrders[rider.AssignedOrders.Count - 1]];
                    g.DrawLine(pathPen, lastPoint, warehousePoint);

                    // 绘制骑手编号标签
                    if (rider.AssignedOrders.Count > 0)
                    {
                        PointF midPoint = new PointF(
                            (warehousePoint.X + firstPoint.X) / 2,
                            (warehousePoint.Y + firstPoint.Y) / 2
                        );

                        // 绘制背景框
                        string label = $"{rider.Name}";
                        Font labelFont = new Font("Arial", 8, FontStyle.Bold);
                        SizeF labelSize = g.MeasureString(label, labelFont);
                        g.FillRectangle(Brushes.White,
                            midPoint.X - labelSize.Width / 2 - 2,
                            midPoint.Y - labelSize.Height / 2 - 2,
                            labelSize.Width + 4,
                            labelSize.Height + 4);
                        g.DrawRectangle(Pens.Gray,
                            midPoint.X - labelSize.Width / 2 - 2,
                            midPoint.Y - labelSize.Height / 2 - 2,
                            labelSize.Width + 4,
                            labelSize.Height + 4);

                        // 绘制文本
                        g.DrawString(label, labelFont, new SolidBrush(riderColor),
                            midPoint.X - labelSize.Width / 2,
                            midPoint.Y - labelSize.Height / 2);
                    }
                }
            }
        }

        private void DrawLegend(Graphics g)
        {
            int legendX = 15;
            int legendY = 15;
            int itemHeight = 28;
            int legendWidth = 200;
            int legendHeight = 180;

            using (Brush bgBrush = new SolidBrush(Color.FromArgb(220, 255, 255, 255)))
            using (Pen borderPen = new Pen(Color.FromArgb(150, 100, 100, 100), 1))
            {
                g.FillRectangle(bgBrush, legendX, legendY, legendWidth, legendHeight);
                g.DrawRectangle(borderPen, legendX, legendY, legendWidth, legendHeight);
            }

            using (Font titleFont = new Font("Arial", 11, FontStyle.Bold))
            {
                g.DrawString("图 例", titleFont, Brushes.Black, legendX + 5, legendY + 5);
            }

            int y = legendY + 35;

            // 仓库图例
            g.FillRectangle(Brushes.Gold, legendX + 10, y - 8, 16, 16);
            g.DrawRectangle(Pens.Black, legendX + 10, y - 8, 16, 16);
            g.DrawString("仓库", this.Font, Brushes.Black, legendX + 35, y - 8);

            y += itemHeight;
            // 配送点图例
            g.FillEllipse(Brushes.SteelBlue, legendX + 10, y - 8, 16, 16);
            g.DrawEllipse(Pens.Black, legendX + 10, y - 8, 16, 16);
            g.DrawString("配送点 (大小表示订单量)", this.Font, Brushes.Black, legendX + 35, y - 8);

            // 骑手路径图例（显示多种颜色）
            y += itemHeight;
            string[] riderNames = new string[] { "骑手1", "骑手2", "骑手3", "骑手4", "骑手5" };
            for (int i = 0; i < 5; i++)
            {
                Color color = mTSPRoute.GetRiderColorStatic(i);
                using (Pen pathPen = new Pen(color, 2))
                {
                    g.DrawLine(pathPen, legendX + 10, y + (i * 5), legendX + 30, y + (i * 5));
                }
                if (i == 0)
                {
                    g.DrawString("骑手路径", this.Font, Brushes.Black, legendX + 35, y - 3);
                    y += 15;
                }
            }

            // 约束状态图例
            y += itemHeight - 10;
            g.DrawString("约束状态:", this.Font, Brushes.Black, legendX + 10, y);
            y += 20;

            // 可行解图例
            g.FillRectangle(Brushes.Green, legendX + 10, y - 8, 12, 12);
            g.DrawRectangle(Pens.Black, legendX + 10, y - 8, 12, 12);
            g.DrawString("可行解", this.Font, Brushes.Black, legendX + 30, y - 8);

            y += 20;
            // 不可行解图例
            g.FillRectangle(Brushes.Red, legendX + 10, y - 8, 12, 12);
            g.DrawRectangle(Pens.Black, legendX + 10, y - 8, 12, 12);
            g.DrawString("不可行解", this.Font, Brushes.Black, legendX + 30, y - 8);
        }

        private void DrawInfoPanel(Graphics g)
        {
            if (mTSPGA == null || mTSPGA.BestRoute == null) return;

            // 创建信息文本
            List<string> infoLines = new List<string>
            {
                $"骑手数量: {mTSPProblem.Riders.Count}",
                $"订单数量: {mTSPProblem.DeliveryPoints.Count}",
                $"最长距离: {mTSPGA.BestRoute.MaxRouteDistance:F2}",
                $"总距离: {mTSPGA.BestRoute.TotalDistance:F2}",
                $"可行性: {(mTSPGA.BestRoute.IsFeasible ? "可行" : "不可行")}",
                $"惩罚值: {mTSPGA.BestRoute.ConstraintPenalty:F2}",
                $"平衡分: {mTSPGA.BestRoute.BalanceScore:F3}",
                $"当前代数: {currentGeneration}"
            };

            // 获取可行性统计
            var (feasible, infeasible) = mTSPGA.GetFeasibilityStats();
            infoLines.Add($"可行解: {feasible}/{mTSPGA.PopulationSize}");

            // 计算优化比例
            if (mTSPGA.History != null && mTSPGA.History.Count > 0)
            {
                // 查找初始距离（第一个非零距离）
                double initialDistance = 0;
                foreach (var record in mTSPGA.History)
                {
                    if (record.BestDistance > 0)
                    {
                        initialDistance = record.BestDistance;
                        break;
                    }
                }

                if (initialDistance > 0 && mTSPGA.BestRoute.MaxRouteDistance > 0)
                {
                    double improvement = (initialDistance - mTSPGA.BestRoute.MaxRouteDistance) / initialDistance * 100;
                    infoLines.Add($"优化比例: {improvement:F1}%");
                }
            }

            // 计算文本大小
            using (Font infoFont = new Font("Arial", 9, FontStyle.Bold))
            {
                float maxWidth = 0;
                float totalHeight = 0;

                foreach (string line in infoLines)
                {
                    SizeF size = g.MeasureString(line, infoFont);
                    maxWidth = Math.Max(maxWidth, size.Width);
                    totalHeight += size.Height;
                }

                // 面板位置和大小
                float panelWidth = maxWidth + 25;
                float panelHeight = totalHeight + 25;
                float panelX = panelMap.Width - panelWidth - 15;
                float panelY = 15;

                // 绘制面板背景
                using (Brush panelBrush = new SolidBrush(Color.FromArgb(220, 255, 255, 255)))
                using (Pen borderPen = new Pen(Color.FromArgb(150, 100, 100, 100), 1))
                {
                    g.FillRectangle(panelBrush, panelX, panelY, panelWidth, panelHeight);
                    g.DrawRectangle(borderPen, panelX, panelY, panelWidth, panelHeight);
                }

                // 绘制文本
                float y = panelY + 15;
                foreach (string line in infoLines)
                {
                    Brush textBrush = Brushes.DarkBlue;
                    if (line.Contains("最长距离")) textBrush = Brushes.DarkGreen;
                    if (line.Contains("优化")) textBrush = Brushes.DarkRed;
                    if (line.Contains("可行性: 可行")) textBrush = Brushes.Green;
                    if (line.Contains("可行性: 不可行")) textBrush = Brushes.Red;

                    g.DrawString(line, infoFont, textBrush, panelX + 10, y);
                    y += g.MeasureString(line, infoFont).Height;
                }
            }
        }

        #endregion

        #region 窗体事件

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);

            // 停止定时器
            if (animationTimer != null && animationTimer.Enabled)
            {
                animationTimer.Stop();
            }

            // 释放资源
            mapGraphics?.Dispose();
            mapBuffer?.Dispose();
        }

        #endregion
    }
}