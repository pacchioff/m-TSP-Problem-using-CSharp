using System;
using System.Collections.Generic;
using System.Linq;

namespace 遗传算法解决单商旅问题
{
    public class mTSPProblem
    {
        public List<City> DeliveryPoints { get; set; } // 配送点（订单）
        public City Warehouse { get; set; } // 仓库
        public List<Rider> Riders { get; set; } // 骑手列表
        public int RiderCount { get; set; } = 5; // 骑手数量
        public int DeliveryCount { get; set; } = 30; // 配送点数量

        // 容量参数
        public double TotalOrderWeight { get; private set; }
        public double TotalOrderVolume { get; private set; }

        // 骑手容量配置（模拟真实场景，骑手能力不同）数值比较固定，实际可以通过随机数摇
        private static readonly (double weight, double volume, double speed)[] RiderConfigs =
        {
            (25.0, 0.6, 1.0),   // 骑手1: 25kg, 0.6m³, 正常速度
            (20.0, 0.5, 1.1),   // 骑手2: 20kg, 0.5m³, 稍快
            (30.0, 0.7, 0.9),   // 骑手3: 30kg, 0.7m³, 稍慢
            (22.0, 0.55, 1.0),  // 骑手4: 22kg, 0.55m³, 正常速度
            (18.0, 0.45, 1.2)   // 骑手5: 18kg, 0.45m³, 快速
        };

        public mTSPProblem()
        {
            // 仓库设置在中心位置
            Warehouse = new City(-1, 400, 300, "仓库", 0, 0);

            // 生成骑手 - 提高容量以确保有可行解
            Riders = new List<Rider>();
            Random random = new Random();

            // 提高骑手容量，确保总容量大于总需求
            double totalCapacityNeeded = 0;

            // 先计算大概需要的总容量
            for (int i = 0; i < RiderCount; i++)
            {
                // 提高骑手容量
                double weight = 30 + random.NextDouble() * 20;  // 30-50kg
                double volume = 0.8 + random.NextDouble() * 0.4; // 0.8-1.2m³
                double speed = 0.9 + random.NextDouble() * 0.3; // 0.9-1.2

                Riders.Add(new Rider(i, weight, volume, $"骑手{i + 1}")
                {
                    SpeedFactor = speed
                });

                totalCapacityNeeded += weight * 0.8; // 假设利用率为80%
            }

            // 生成30个订单 - 确保总需求不超过总容量
            DeliveryPoints = new List<City>();
            TotalOrderWeight = 0;
            TotalOrderVolume = 0;

            // 计算每个订单的平均大小
            double avgWeight = totalCapacityNeeded / DeliveryCount * 0.7; // 预留30%余量
            double avgVolume = 0.05; // 平均体积

            for (int i = 0; i < DeliveryCount; i++)
            {
                // 在仓库周围随机生成配送点
                double angle = random.NextDouble() * 2 * Math.PI;
                double radius = 80 + random.NextDouble() * 240; // 距离仓库80-320单位

                double x = Warehouse.X + radius * Math.Cos(angle);
                double y = Warehouse.Y + radius * Math.Sin(angle);

                // 生成合理大小的订单，确保总需求不超过总容量
                double weight = Math.Min(avgWeight * (0.5 + random.NextDouble()), 15); // 最大15kg
                double volume = Math.Min(avgVolume * (0.3 + random.NextDouble()), 0.15); // 最大0.15m³

                // 检查是否超过总容量
                if (TotalOrderWeight + weight > totalCapacityNeeded * 0.9)
                {
                    weight = Math.Max(1.0, totalCapacityNeeded * 0.9 - TotalOrderWeight);
                }

                if (TotalOrderVolume + volume > totalCapacityNeeded * 0.1) // 体积容量按比例计算
                {
                    volume = Math.Max(0.01, totalCapacityNeeded * 0.1 - TotalOrderVolume);
                }

                var order = new City(i, x, y, $"订单{i + 1}", weight, volume);
                DeliveryPoints.Add(order);

                TotalOrderWeight += weight;
                TotalOrderVolume += volume;
            }

            // 打印统计信息
            double totalCapacityWeight = Riders.Sum(r => r.MaxWeight);
            double totalCapacityVolume = Riders.Sum(r => r.MaxVolume);

            Console.WriteLine($"=== 问题实例统计 ===");
            Console.WriteLine($"骑手数量: {RiderCount}");
            Console.WriteLine($"订单数量: {DeliveryCount}");
            Console.WriteLine($"订单总重量: {TotalOrderWeight:F1}kg (占容量{TotalOrderWeight / totalCapacityWeight:P0})");
            Console.WriteLine($"订单总体积: {TotalOrderVolume:F2}m³ (占容量{TotalOrderVolume / totalCapacityVolume:P0})");
            Console.WriteLine($"骑手总载重能力: {totalCapacityWeight:F1}kg");
            Console.WriteLine($"骑手总体积能力: {totalCapacityVolume:F2}m³");

            // 确保有可行解
            if (TotalOrderWeight > totalCapacityWeight || TotalOrderVolume > totalCapacityVolume)
            {
                Console.WriteLine($"警告：总需求超过总容量，调整订单大小...");
                // 这里可以添加调整逻辑，但我们已经在上面的循环中控制了
            }
        }

        // 获取骑手的平均容量（用于平衡评估）
        public double GetAverageWeightCapacity()
        {
            return Riders.Average(r => r.MaxWeight);
        }

        public double GetAverageVolumeCapacity()
        {
            return Riders.Average(r => r.MaxVolume);
        }
    }
}