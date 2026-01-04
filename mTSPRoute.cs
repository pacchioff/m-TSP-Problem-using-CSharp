using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace 遗传算法解决单商旅问题
{
    public class mTSPRoute
    {
        public List<Rider> Riders { get; set; } // 骑手列表（包含分配的订单）
        public double MaxRouteDistance { get; set; } // 最长路径距离（主要优化目标）
        public double TotalDistance { get; set; } // 总路径距离（次要优化目标）
        public double Fitness { get; set; }

        // 约束违反惩罚
        public double ConstraintPenalty { get; set; } = 0;
        public bool IsFeasible { get; set; } = true;

        // 平衡性指标
        public double BalanceScore { get; set; } = 0;

        // 颜色列表用于绘图
        private static readonly Color[] RiderColors = new Color[]
        {
            Color.Red,
            Color.Blue,
            Color.Green,
            Color.Orange,
            Color.Purple,
            Color.Brown,
            Color.Pink,
            Color.Teal,
            Color.Magenta,
            Color.Gold
        };

        public Color GetRiderColor(int riderIndex)
        {
            if (riderIndex >= 0 && riderIndex < RiderColors.Length)
                return RiderColors[riderIndex];
            return Color.Black;
        }

        public static Color GetRiderColorStatic(int riderIndex)
        {
            if (riderIndex >= 0 && riderIndex < RiderColors.Length)
                return RiderColors[riderIndex];
            return Color.Black;
        }

        // 计算平衡性得分（越低越好，表示负载越均衡）
        public double CalculateBalanceScore()
        {
            if (Riders == null || Riders.Count == 0) return 0;

            // 计算每个骑手的利用率
            var utilizations = Riders.Select(r => r.GetUtilization()).ToList();

            // 计算标准差（越小越平衡）
            double mean = utilizations.Average();
            double sumSquares = utilizations.Sum(u => Math.Pow(u - mean, 2));
            double stdDev = Math.Sqrt(sumSquares / utilizations.Count);

            return stdDev;
        }

        // 检查约束违反情况
        public (double penalty, bool feasible) CheckConstraints()
        {
            double penalty = 0;
            bool feasible = true;

            foreach (var rider in Riders)
            {
                // 检查重量约束
                if (rider.CurrentWeight > rider.MaxWeight)
                {
                    double violation = rider.CurrentWeight - rider.MaxWeight;
                    penalty += violation * 100; // 重量超载惩罚系数
                    feasible = false;
                }

                // 检查体积约束
                if (rider.CurrentVolume > rider.MaxVolume)
                {
                    double violation = rider.CurrentVolume - rider.MaxVolume;
                    penalty += violation * 500; // 体积超载惩罚系数（体积通常更重要）
                    feasible = false;
                }

                // 检查是否有订单被重复分配（通过订单ID）
                var orderIds = rider.AssignedOrders.Select(o => o.Id).ToList();
                if (orderIds.Distinct().Count() != orderIds.Count)
                {
                    penalty += 10000; // 重复分配惩罚
                    feasible = false;
                }
            }

            // 检查所有订单是否都被分配
            var allAssignedOrders = Riders.SelectMany(r => r.AssignedOrders).ToList();
            var allOrderIds = allAssignedOrders.Select(o => o.Id).ToList();
            if (allOrderIds.Distinct().Count() != allOrderIds.Count)
            {
                penalty += 5000; // 订单重复分配惩罚
                feasible = false;
            }

            return (penalty, feasible);
        }

        // 深度复制
        public mTSPRoute DeepClone()
        {
            var clone = new mTSPRoute
            {
                Riders = new List<Rider>(),
                MaxRouteDistance = this.MaxRouteDistance,
                TotalDistance = this.TotalDistance,
                Fitness = this.Fitness,
                ConstraintPenalty = this.ConstraintPenalty,
                IsFeasible = this.IsFeasible,
                BalanceScore = this.BalanceScore
            };

            foreach (var rider in this.Riders)
            {
                var newRider = new Rider(rider.Id, rider.MaxWeight, rider.MaxVolume, rider.Name)
                {
                    SpeedFactor = rider.SpeedFactor,
                    CurrentWeight = rider.CurrentWeight,
                    CurrentVolume = rider.CurrentVolume
                };

                // 深度复制订单列表
                newRider.AssignedOrders = new List<City>(rider.AssignedOrders);
                clone.Riders.Add(newRider);
            }

            return clone;
        }

        // 浅复制（仅复制引用）
        public mTSPRoute ShallowClone()
        {
            var clone = new mTSPRoute
            {
                Riders = new List<Rider>(this.Riders),
                MaxRouteDistance = this.MaxRouteDistance,
                TotalDistance = this.TotalDistance,
                Fitness = this.Fitness,
                ConstraintPenalty = this.ConstraintPenalty,
                IsFeasible = this.IsFeasible,
                BalanceScore = this.BalanceScore
            };

            return clone;
        }

        // 获取所有骑手的所有订单（扁平化视图，用于绘图等）
        public List<List<City>> GetRiderRoutes()
        {
            return Riders.Select(r => r.AssignedOrders).ToList();
        }

        // 获取骑手i的路径
        public List<City> GetRiderRoute(int riderIndex)
        {
            if (riderIndex >= 0 && riderIndex < Riders.Count)
                return Riders[riderIndex].AssignedOrders;
            return new List<City>();
        }

        // 获取所有订单的总数
        public int TotalOrdersAssigned()
        {
            return Riders.Sum(r => r.AssignedOrders.Count);
        }

        public override string ToString()
        {
            string result = $"可行性: {IsFeasible}, 最长距离: {MaxRouteDistance:F2}, 总距离: {TotalDistance:F2}, 惩罚: {ConstraintPenalty:F2}, 平衡分: {BalanceScore:F3}\n";

            foreach (var rider in Riders)
            {
                result += $"  {rider.Name}: {rider.AssignedOrders.Count}个订单, 负载{rider.CurrentWeight:F1}/{rider.MaxWeight:F1}kg, {rider.CurrentVolume:F2}/{rider.MaxVolume:F2}m³\n";
            }

            return result;
        }
    }
}