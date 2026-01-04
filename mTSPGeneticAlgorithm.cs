using System;
using System.Collections.Generic;
using System.Linq;

namespace 遗传算法解决单商旅问题
{
    public class mTSPGeneticAlgorithm
    {
        private Random random = new Random();
        public DistanceMatrix DistanceMatrix { get; private set; }

        // 优化后的参数
        public int PopulationSize { get; set; } = 150;  // 增加种群大小以增加多样性
        public double MutationRate { get; set; } = 0.15; // 增加变异率
        public double CrossoverRate { get; set; } = 0.7;
        public double EliteRate { get; set; } = 0.05;   // 减少精英率
        public int MaxGenerations { get; set; } = 800;
        public int StagnationLimit { get; set; } = 100;

        // 约束权重参数 - 调整为更温和的惩罚
        public double WeightPenaltyFactor { get; set; } = 50;  // 降低惩罚系数
        public double VolumePenaltyFactor { get; set; } = 100;
        public double BalanceWeight { get; set; } = 0.2;

        public City Warehouse { get; set; }
        public List<City> DeliveryPoints { get; set; }
        public List<Rider> Riders { get; set; }

        public List<mTSPRoute> Population { get; private set; }
        public mTSPRoute BestRoute { get; private set; }
        public List<GenerationRecord> History { get; private set; }

        // 添加性能监控
        private int totalGenerations = 0;
        private int feasibleSolutionCount = 0;

        public mTSPGeneticAlgorithm(DistanceMatrix dm, City warehouse, List<City> deliveryPoints, List<Rider> riders)
        {
            DistanceMatrix = dm ?? throw new ArgumentNullException(nameof(dm));
            Warehouse = warehouse ?? throw new ArgumentNullException(nameof(warehouse));
            DeliveryPoints = deliveryPoints ?? throw new ArgumentNullException(nameof(deliveryPoints));
            Riders = riders ?? throw new ArgumentNullException(nameof(riders));
            History = new List<GenerationRecord>();
        }

        public void InitializePopulation()
        {
            Population = new List<mTSPRoute>();
            feasibleSolutionCount = 0;

            Console.WriteLine("开始初始化种群...");

            // 使用多种初始化策略来增加多样性
            for (int i = 0; i < PopulationSize; i++)
            {
                mTSPRoute route = null;

                // 使用不同的初始化策略
                if (i % 3 == 0)
                {
                    route = GenerateRandomRouteByCapacity();  // 基于容量分配
                }
                else if (i % 3 == 1)
                {
                    route = GenerateRandomRouteByDistance();  // 基于距离分配
                }
                else
                {
                    route = GenerateRandomRouteBalanced();    // 平衡分配
                }

                CalculateRouteMetrics(route);
                Population.Add(route);

                if (route.IsFeasible) feasibleSolutionCount++;

                // 显示进度
                if (i % 20 == 0)
                {
                    Console.WriteLine($"已生成 {i + 1}/{PopulationSize} 个个体，可行解: {feasibleSolutionCount}");
                }
            }

            SortPopulation();
            BestRoute = Population[0].DeepClone();

            Console.WriteLine($"种群初始化完成，总个体数: {Population.Count}, 可行解数: {feasibleSolutionCount}");
            Console.WriteLine($"最佳个体: {BestRoute}");
        }

        // 策略1: 基于容量分配（优先考虑容量约束）
        private mTSPRoute GenerateRandomRouteByCapacity()
        {
            var route = new mTSPRoute();
            route.Riders = new List<Rider>();

            // 深拷贝骑手
            foreach (var rider in Riders)
            {
                var newRider = new Rider(rider.Id, rider.MaxWeight, rider.MaxVolume, rider.Name)
                {
                    SpeedFactor = rider.SpeedFactor
                };
                route.Riders.Add(newRider);
            }

            // 按容量利用率排序骑手（负载最小的先分配）
            var sortedRiders = route.Riders.OrderBy(r => r.GetUtilization()).ToList();

            // 按订单大小排序（先分配大订单，更容易满足约束）
            var sortedOrders = DeliveryPoints
                .OrderByDescending(o => o.Weight + o.Volume * 10) // 体积权重更高
                .ToList();

            foreach (var order in sortedOrders)
            {
                bool assigned = false;

                // 尝试分配给可以容纳该订单且负载最小的骑手
                foreach (var rider in sortedRiders.OrderBy(r => r.GetUtilization()))
                {
                    if (rider.CanAddOrder(order))
                    {
                        rider.AddOrder(order);
                        assigned = true;
                        break;
                    }
                }

                // 如果没有骑手能容纳，分配给负载最小的骑手（会产生惩罚）
                if (!assigned)
                {
                    var minRider = sortedRiders.OrderBy(r => r.GetUtilization()).First();
                    minRider.AddOrder(order);
                }

                // 重新排序骑手（更新利用率）
                sortedRiders = sortedRiders.OrderBy(r => r.GetUtilization()).ToList();
            }

            return route;
        }

        // 策略2: 基于距离分配（优先考虑路径优化）
        private mTSPRoute GenerateRandomRouteByDistance()
        {
            var route = new mTSPRoute();
            route.Riders = new List<Rider>();

            // 深拷贝骑手
            foreach (var rider in Riders)
            {
                var newRider = new Rider(rider.Id, rider.MaxWeight, rider.MaxVolume, rider.Name)
                {
                    SpeedFactor = rider.SpeedFactor
                };
                route.Riders.Add(newRider);
            }

            // 将配送点分组分配给骑手
            int pointsPerRider = (int)Math.Ceiling((double)DeliveryPoints.Count / route.Riders.Count);

            // 按距离仓库的远近分组
            var orderedPoints = DeliveryPoints
                .OrderBy(p => DistanceMatrix.GetDistance(Warehouse, p))
                .ToList();

            for (int i = 0; i < route.Riders.Count; i++)
            {
                int startIdx = i * pointsPerRider;
                int endIdx = Math.Min(startIdx + pointsPerRider, orderedPoints.Count);

                for (int j = startIdx; j < endIdx; j++)
                {
                    route.Riders[i].AddOrder(orderedPoints[j]);
                }
            }

            return route;
        }

        // 策略3: 平衡分配（尝试平衡负载和距离）
        private mTSPRoute GenerateRandomRouteBalanced()
        {
            var route = new mTSPRoute();
            route.Riders = new List<Rider>();

            // 深拷贝骑手
            foreach (var rider in Riders)
            {
                var newRider = new Rider(rider.Id, rider.MaxWeight, rider.MaxVolume, rider.Name)
                {
                    SpeedFactor = rider.SpeedFactor
                };
                route.Riders.Add(newRider);
            }

            // 随机分配，但确保每个骑手至少有一个订单
            var shuffledOrders = DeliveryPoints.OrderBy(x => random.Next()).ToList();

            // 先给每个骑手分配一个订单
            for (int i = 0; i < Math.Min(route.Riders.Count, shuffledOrders.Count); i++)
            {
                route.Riders[i].AddOrder(shuffledOrders[i]);
            }

            // 分配剩余订单
            for (int i = route.Riders.Count; i < shuffledOrders.Count; i++)
            {
                // 选择当前负载最小的骑手
                var selectedRider = route.Riders
                    .OrderBy(r => r.GetUtilization())
                    .FirstOrDefault(r => r.CanAddOrder(shuffledOrders[i]));

                if (selectedRider != null)
                {
                    selectedRider.AddOrder(shuffledOrders[i]);
                }
                else
                {
                    // 如果所有骑手都不能容纳，分配给负载最小的骑手
                    var minRider = route.Riders.OrderBy(r => r.GetUtilization()).First();
                    minRider.AddOrder(shuffledOrders[i]);
                }
            }

            return route;
        }

        private void CalculateRouteMetrics(mTSPRoute route)
        {
            double maxRouteDistance = 0;
            double totalDistance = 0;

            // 检查约束并计算惩罚
            var (penalty, feasible) = route.CheckConstraints();
            route.ConstraintPenalty = penalty;
            route.IsFeasible = feasible;

            // 计算每个骑手的路径距离
            foreach (var rider in route.Riders)
            {
                if (rider.AssignedOrders.Count == 0)
                {
                    continue; // 跳过没有订单的骑手
                }

                double routeDistance = CalculateRiderDistance(rider);
                totalDistance += routeDistance;

                // 考虑速度差异
                double routeTime = routeDistance / rider.SpeedFactor;
                maxRouteDistance = Math.Max(maxRouteDistance, routeTime);
            }

            route.MaxRouteDistance = maxRouteDistance;
            route.TotalDistance = totalDistance;

            // 计算平衡性得分（考虑负载平衡）
            route.BalanceScore = route.CalculateBalanceScore();

            // 改进的适应度函数：鼓励更长的路径和更平衡的分配
            // 惩罚不可行解，但不过度惩罚
            double penaltyFactor = feasible ? 1.0 : 0.8;

            // 适应度 = 1 / (最长路径时间 + 惩罚项 + 平衡性惩罚 + 0.1 * 总距离/总订单数)
            // 这里我们鼓励骑手多接订单（降低平均每单距离）
            double ordersPerRider = (double)route.Riders.Sum(r => r.AssignedOrders.Count) / route.Riders.Count;
            double efficiencyBonus = ordersPerRider > 2 ? 0.5 / ordersPerRider : 0; // 鼓励每个骑手至少接2单

            route.Fitness = penaltyFactor / (
                maxRouteDistance * 1.0 +
                route.ConstraintPenalty * 0.1 +  // 降低惩罚权重
                route.BalanceScore * 50 * BalanceWeight +
                0.1 * (totalDistance / DeliveryPoints.Count) -
                efficiencyBonus + 0.0001);
        }

        private double CalculateRiderDistance(Rider rider)
        {
            if (rider.AssignedOrders.Count == 0) return 0;

            // 使用最近邻算法优化路径顺序
            var optimizedRoute = OptimizeRiderRoute(rider.AssignedOrders);

            double distance = 0;

            // 仓库 -> 第一个配送点
            distance += DistanceMatrix.GetDistance(Warehouse, optimizedRoute[0]);

            // 配送点之间
            for (int i = 0; i < optimizedRoute.Count - 1; i++)
            {
                distance += DistanceMatrix.GetDistance(optimizedRoute[i], optimizedRoute[i + 1]);
            }

            // 最后一个配送点 -> 仓库
            distance += DistanceMatrix.GetDistance(optimizedRoute[optimizedRoute.Count - 1], Warehouse);

            return distance;
        }

        private List<City> OptimizeRiderRoute(List<City> route)
        {
            if (route.Count <= 2) return new List<City>(route);

            var optimized = new List<City>();
            var remaining = new List<City>(route);

            // 从离仓库最近的点开始
            City current = remaining.OrderBy(p => DistanceMatrix.GetDistance(Warehouse, p)).First();
            optimized.Add(current);
            remaining.Remove(current);

            // 最近邻算法
            while (remaining.Count > 0)
            {
                City next = remaining.OrderBy(p => DistanceMatrix.GetDistance(current, p)).First();
                optimized.Add(next);
                remaining.Remove(next);
                current = next;
            }

            return optimized;
        }

        public void RunGeneration(int generation)
        {
            totalGenerations++;

            if (Population == null || Population.Count == 0)
            {
                Console.WriteLine($"第 {generation} 代: 种群为空，跳过");
                return;
            }

            var nextGeneration = new List<mTSPRoute>();
            feasibleSolutionCount = 0;

            // 精英保留
            int eliteCount = Math.Max(1, (int)(PopulationSize * EliteRate));
            for (int i = 0; i < eliteCount; i++)
            {
                var elite = Population[i].DeepClone();
                nextGeneration.Add(elite);
                if (elite.IsFeasible) feasibleSolutionCount++;
            }

            // 交叉和变异生成剩余个体
            while (nextGeneration.Count < PopulationSize)
            {
                try
                {
                    if (random.NextDouble() < CrossoverRate && nextGeneration.Count < PopulationSize - 1)
                    {
                        var parent1 = SelectParent();
                        var parent2 = SelectParent();

                        // 确保选择了不同的父代
                        if (parent1 != null && parent2 != null && !parent1.Equals(parent2))
                        {
                            var child = Crossover(parent1, parent2);

                            if (child != null)
                            {
                                if (random.NextDouble() < MutationRate)
                                {
                                    Mutate(child);
                                }

                                CalculateRouteMetrics(child);
                                nextGeneration.Add(child);
                                if (child.IsFeasible) feasibleSolutionCount++;

                                // 如果还需要更多个体，尝试再生成一个
                                if (nextGeneration.Count < PopulationSize)
                                {
                                    var child2 = Crossover(parent2, parent1); // 交换父母顺序
                                    if (child2 != null)
                                    {
                                        if (random.NextDouble() < MutationRate)
                                        {
                                            Mutate(child2);
                                        }

                                        CalculateRouteMetrics(child2);
                                        nextGeneration.Add(child2);
                                        if (child2.IsFeasible) feasibleSolutionCount++;
                                    }
                                }
                            }
                        }
                    }
                    else if (nextGeneration.Count < PopulationSize)
                    {
                        // 直接选择父代（无性繁殖）
                        var parent = SelectParent();
                        if (parent != null)
                        {
                            var child = parent.DeepClone();

                            // 小概率变异
                            if (random.NextDouble() < MutationRate * 0.5)
                            {
                                Mutate(child);
                                CalculateRouteMetrics(child);
                            }

                            nextGeneration.Add(child);
                            if (child.IsFeasible) feasibleSolutionCount++;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"第 {generation} 代生成个体时出错: {ex.Message}");
                    // 如果出错，添加一个随机个体
                    var randomRoute = GenerateRandomRouteByCapacity();
                    CalculateRouteMetrics(randomRoute);
                    nextGeneration.Add(randomRoute);
                    if (randomRoute.IsFeasible) feasibleSolutionCount++;
                }
            }

            // 确保种群大小正确
            if (nextGeneration.Count > PopulationSize)
            {
                nextGeneration = nextGeneration.Take(PopulationSize).ToList();
            }

            Population = nextGeneration;
            SortPopulation();

            // 更新最佳路径
            if (Population[0].Fitness > BestRoute.Fitness)
            {
                BestRoute = Population[0].DeepClone();
                Console.WriteLine($"第 {generation} 代: 发现新的最佳个体，适应度 = {BestRoute.Fitness:F6}, " +
                                $"最长距离 = {BestRoute.MaxRouteDistance:F2}, " +
                                $"可行 = {BestRoute.IsFeasible}");
            }

            // 记录历史数据
            var record = new GenerationRecord
            {
                Generation = generation,
                BestDistance = Population[0].MaxRouteDistance,
                AverageDistance = Population.Average(r => r.MaxRouteDistance),
                WorstDistance = Population.Last().MaxRouteDistance,
                TotalDistance = Population[0].TotalDistance, // 记录总距离
                BestFitness = Population[0].Fitness, // 记录适应度
                FeasibleCount = feasibleSolutionCount,
                AverageOrdersPerRider = Population.Average(r =>
                    r.Riders.Sum(rr => rr.AssignedOrders.Count) / (double)r.Riders.Count)
            };
            History.Add(record);

            // 每50代输出一次详细状态
            if (generation % 50 == 0 || generation == 1)
            {
                Console.WriteLine($"第 {generation} 代: " +
                                $"最佳={Population[0].MaxRouteDistance:F2}, " +
                                $"平均={Population.Average(r => r.MaxRouteDistance):F2}, " +
                                $"可行解={feasibleSolutionCount}/{PopulationSize}, " +
                                $"平均每骑手订单数={record.AverageOrdersPerRider:F1}");
            }
        }

        private mTSPRoute SelectParent()
        {
            // 改进的锦标赛选择：增加多样性
            int tournamentSize = Math.Max(2, PopulationSize / 15);
            List<mTSPRoute> tournament = new List<mTSPRoute>();

            // 随机选择锦标赛参与者
            for (int i = 0; i < tournamentSize; i++)
            {
                int idx = random.Next(Population.Count);
                tournament.Add(Population[idx]);
            }

            // 优先选择可行解
            var feasible = tournament.Where(r => r.IsFeasible).ToList();
            if (feasible.Count > 0)
            {
                return feasible.OrderByDescending(r => r.Fitness).First();
            }

            // 如果没有可行解，选择适应度最高的
            return tournament.OrderByDescending(r => r.Fitness).First();
        }

        private mTSPRoute Crossover(mTSPRoute parent1, mTSPRoute parent2)
        {
            if (parent1 == null || parent2 == null) return null;

            // 使用改进的交叉操作：均匀交叉
            var child = new mTSPRoute();
            child.Riders = new List<Rider>();

            // 初始化子代骑手
            foreach (var rider in Riders)
            {
                var newRider = new Rider(rider.Id, rider.MaxWeight, rider.MaxVolume, rider.Name)
                {
                    SpeedFactor = rider.SpeedFactor
                };
                child.Riders.Add(newRider);
            }

            // 为每个订单选择来自哪个父代
            foreach (var order in DeliveryPoints)
            {
                mTSPRoute selectedParent = random.NextDouble() < 0.5 ? parent1 : parent2;

                // 查找该订单在选定父代中的分配骑手
                Rider sourceRider = null;
                foreach (var rider in selectedParent.Riders)
                {
                    if (rider.AssignedOrders.Any(o => o.Id == order.Id))
                    {
                        sourceRider = rider;
                        break;
                    }
                }

                if (sourceRider != null)
                {
                    // 尝试分配给子代中对应的骑手
                    var targetRider = child.Riders.FirstOrDefault(r => r.Id == sourceRider.Id);
                    if (targetRider != null)
                    {
                        if (targetRider.CanAddOrder(order))
                        {
                            targetRider.AddOrder(order);
                        }
                        else
                        {
                            // 如果对应骑手不能容纳，尝试其他骑手
                            AssignOrderToBestRider(child, order);
                        }
                    }
                }
                else
                {
                    // 如果父代中没有这个订单，随机分配
                    AssignOrderToBestRider(child, order);
                }
            }

            return child;
        }

        private void AssignOrderToBestRider(mTSPRoute route, City order)
        {
            // 尝试找到可以容纳该订单且负载最小的骑手
            var eligibleRiders = route.Riders
                .Where(r => r.CanAddOrder(order))
                .OrderBy(r => r.GetUtilization())
                .ToList();


            if (eligibleRiders.Count > 0)
            {
                eligibleRiders[0].AddOrder(order);
            }
            else
            {
                // 如果都不能容纳，分配给负载最小的骑手
                var minRider = route.Riders.OrderBy(r => r.GetUtilization()).First();
                minRider.AddOrder(order);
            }
        }

        private void Mutate(mTSPRoute route)
        {
            if (route == null || route.Riders.Sum(r => r.AssignedOrders.Count) < 2) return;

            // 使用多种变异操作
            double mutationType = random.NextDouble();

            if (mutationType < 0.4)
            {
                // 交换两个订单的骑手分配
                PerformSwapMutation(route);
            }
            else if (mutationType < 0.7)
            {
                // 重新分配一个订单
                PerformReassignMutation(route);
            }
            else if (mutationType < 0.9)
            {
                // 反转一个骑手的路径顺序
                PerformReverseMutation(route);
            }
            else
            {
                // 随机交换一个骑手内部的两个订单顺序
                PerformInternalSwapMutation(route);
            }
        }

        private void PerformSwapMutation(mTSPRoute route)
        {
            // 选择两个有订单的骑手
            var ridersWithOrders = route.Riders.Where(r => r.AssignedOrders.Count > 0).ToList();
            if (ridersWithOrders.Count < 2) return;

            int idx1 = random.Next(ridersWithOrders.Count);
            int idx2;
            do
            {
                idx2 = random.Next(ridersWithOrders.Count);
            } while (idx1 == idx2);

            var rider1 = ridersWithOrders[idx1];
            var rider2 = ridersWithOrders[idx2];

            // 从每个骑手随机选择一个订单
            int orderIdx1 = random.Next(rider1.AssignedOrders.Count);
            int orderIdx2 = random.Next(rider2.AssignedOrders.Count);

            var order1 = rider1.AssignedOrders[orderIdx1];
            var order2 = rider2.AssignedOrders[orderIdx2];

            // 检查交换是否可行
            bool canSwap = (rider1.CurrentWeight - order1.Weight + order2.Weight <= rider1.MaxWeight) &&
                          (rider1.CurrentVolume - order1.Volume + order2.Volume <= rider1.MaxVolume) &&
                          (rider2.CurrentWeight - order2.Weight + order1.Weight <= rider2.MaxWeight) &&
                          (rider2.CurrentVolume - order2.Volume + order1.Volume <= rider2.MaxVolume);

            if (canSwap)
            {
                // 执行交换
                rider1.AssignedOrders[orderIdx1] = order2;
                rider2.AssignedOrders[orderIdx2] = order1;

                // 更新当前负载
                rider1.CurrentWeight = rider1.CurrentWeight - order1.Weight + order2.Weight;
                rider1.CurrentVolume = rider1.CurrentVolume - order1.Volume + order2.Volume;
                rider2.CurrentWeight = rider2.CurrentWeight - order2.Weight + order1.Weight;
                rider2.CurrentVolume = rider2.CurrentVolume - order2.Volume + order1.Volume;
            }
        }

        private void PerformReassignMutation(mTSPRoute route)
        {
            // 随机选择一个有订单的骑手
            var ridersWithOrders = route.Riders.Where(r => r.AssignedOrders.Count > 0).ToList();
            if (ridersWithOrders.Count == 0) return;

            var sourceRider = ridersWithOrders[random.Next(ridersWithOrders.Count)];
            if (sourceRider.AssignedOrders.Count == 0) return;

            // 随机选择一个订单
            int orderIdx = random.Next(sourceRider.AssignedOrders.Count);
            var order = sourceRider.AssignedOrders[orderIdx];

            // 从原骑手移除订单
            sourceRider.AssignedOrders.RemoveAt(orderIdx);
            sourceRider.CurrentWeight -= order.Weight;
            sourceRider.CurrentVolume -= order.Volume;

            // 随机选择另一个骑手（可能不同）
            var targetRiders = route.Riders.Where(r => r != sourceRider).ToList();
            if (targetRiders.Count == 0) return;

            var targetRider = targetRiders[random.Next(targetRiders.Count)];
            targetRider.AddOrder(order);
        }

        private void PerformReverseMutation(mTSPRoute route)
        {
            // 随机选择一个有足够订单的骑手
            var eligibleRiders = route.Riders.Where(r => r.AssignedOrders.Count >= 2).ToList();
            if (eligibleRiders.Count == 0) return;

            var rider = eligibleRiders[random.Next(eligibleRiders.Count)];

            // 反转订单顺序
            rider.AssignedOrders.Reverse();
        }

        private void PerformInternalSwapMutation(mTSPRoute route)
        {
            // 随机选择一个有足够订单的骑手
            var eligibleRiders = route.Riders.Where(r => r.AssignedOrders.Count >= 2).ToList();
            if (eligibleRiders.Count == 0) return;

            var rider = eligibleRiders[random.Next(eligibleRiders.Count)];

            // 随机选择两个不同的订单索引
            int idx1 = random.Next(rider.AssignedOrders.Count);
            int idx2;
            do
            {
                idx2 = random.Next(rider.AssignedOrders.Count);
            } while (idx1 == idx2);

            // 交换两个订单的位置
            var temp = rider.AssignedOrders[idx1];
            rider.AssignedOrders[idx1] = rider.AssignedOrders[idx2];
            rider.AssignedOrders[idx2] = temp;
        }

        private void SortPopulation()
        {
            if (Population != null)
            {
                // 排序规则：可行解优先，然后按适应度降序，然后按总距离升序
                Population = Population.OrderByDescending(r => r.IsFeasible)
                                       .ThenByDescending(r => r.Fitness)
                                       .ThenBy(r => r.TotalDistance)
                                       .ToList();
            }
        }

        public bool CheckStagnation()
        {
            if (History.Count < StagnationLimit)
                return false;

            // 检查最近StagnationLimit代是否没有改善
            double recentBest = History[History.Count - StagnationLimit].BestDistance;
            double currentBest = BestRoute.MaxRouteDistance;

            // 如果最近StagnationLimit代都没有改善（改善小于0.5%），认为停滞
            return Math.Abs(currentBest - recentBest) / (recentBest + 0.0001) < 0.005;
        }

        // 获取可行性统计
        public (int feasible, int infeasible) GetFeasibilityStats()
        {
            if (Population == null) return (0, 0);

            int feasible = Population.Count(r => r.IsFeasible);
            int infeasible = Population.Count(r => !r.IsFeasible);

            return (feasible, infeasible);
        }
    }
}