using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 遗传算法解决单商旅问题
{
    //遗传算法核心
    public class GeneticAlgorithm
    {
        private Random random = new Random();
        private DistanceMatrix distanceMatrix;

        public int PopulationSize { get; set; } = 170;    //种群大小
        public double MutationRate { get; set; } = 0.02;  //变异率
        public double CrossoverRate { get; set; } = 0.7;  //交叉率
        public double EliteRate { get; set; } = 0.1;      //精英率
        public int MaxGenerations { get; set; } = 1000;    //最多遗传代数
        public int StagnationLimit { get; set; } = 50;    //终止迭代

        public List<Route> Population { get; private set; }
        public Route BestRoute { get; private set; }
        public List<GenerationRecord> History { get; private set; }

        public GeneticAlgorithm(DistanceMatrix ?dm)
        {
            distanceMatrix = dm ?? throw new ArgumentNullException(nameof(dm));
            History = new List<GenerationRecord>();
        }

        public void InitializePopulation(List<City> cities)
        {
            if (cities == null || cities.Count < 2)
                throw new ArgumentException("至少需要2个城市");

            Population = new List<Route>();

            // 创建初始种群
            for (int i = 0; i < PopulationSize; i++)
            {
                var route = new Route(cities, true);
                route.CalculateDistance(distanceMatrix);
                Population.Add(route);
            }

            SortPopulation();
            BestRoute = Population[0].Clone();

            // 确保BestRoute的距离是正确的
            BestRoute.CalculateDistance(distanceMatrix);

            // 记录初始状态 - 使用Population[0]的距离，而不是BestRoute的距离
            var initialRecord = new GenerationRecord
            {
                Generation = 0,
                BestDistance = Population[0].Distance,
                AverageDistance = Population.Average(r => r.Distance),
                WorstDistance = Population.Last().Distance
            };
            History.Add(initialRecord);

            Console.WriteLine($"初始化种群完成，最佳距离: {Population[0].Distance:F2}");
        }

        public void RunGeneration(int generation)
        {
            if (Population == null || Population.Count == 0)
                return;

            var nextGeneration = new List<Route>();

            // 精英保留
            int eliteCount = Math.Max(1, (int)(PopulationSize * EliteRate));
            for (int i = 0; i < eliteCount; i++)
            {
                var eliteRoute = Population[i].Clone();
                // 确保精英个体的距离被复制
                eliteRoute.CalculateDistance(distanceMatrix);
                nextGeneration.Add(eliteRoute);
            }

            // 交叉和变异生成剩余个体
            while (nextGeneration.Count < PopulationSize)
            {
                if (random.NextDouble() < CrossoverRate)
                {
                    var parent1 = SelectParent();
                    var parent2 = SelectParent();
                    var child = OrderedCrossover(parent1, parent2);

                    if (child != null)
                    {
                        // 变异
                        if (random.NextDouble() < MutationRate)
                        {
                            Mutate(child);
                        }

                        child.CalculateDistance(distanceMatrix);
                        nextGeneration.Add(child);
                    }
                }
                else
                {
                    // 直接选择父代
                    var parent = SelectParent();
                    var child = parent.Clone();
                    child.CalculateDistance(distanceMatrix);
                    nextGeneration.Add(child);
                }
            }

            Population = nextGeneration;
            SortPopulation();

            // 更新最佳路径 - 使用当前种群最佳
            if (Population[0].Distance < BestRoute.Distance || BestRoute.Distance <= 0)
            {
                BestRoute = Population[0].Clone();
                BestRoute.CalculateDistance(distanceMatrix);
            }

            // 记录历史数据 - 确保使用当前种群的最佳距离
            var record = new GenerationRecord
            {
                Generation = generation,
                BestDistance = Population[0].Distance,
                AverageDistance = Population.Average(r => r.Distance),
                WorstDistance = Population.Last().Distance,
                TotalDistance = Population[0].Distance, // 对于TSP，总距离就是最佳距离
                BestFitness = Population[0].Fitness
            };
            History.Add(record);
        }

        private Route SelectParent()
        {
            // 锦标赛选择
            int tournamentSize = Math.Max(3, PopulationSize / 20);
            Route best = null;

            for (int i = 0; i < tournamentSize; i++)
            {
                int idx = random.Next(Population.Count);
                var candidate = Population[idx];

                if (best == null || candidate.Fitness > best.Fitness)
                {
                    best = candidate;
                }
            }

            return best;
        }

        private Route OrderedCrossover(Route parent1, Route parent2)
        {
            if (parent1 == null || parent2 == null || parent1.Cities == null || parent2.Cities == null)
                return null;

            int size = parent1.Cities.Count;
            var childCities = new List<City>();

            // 随机选择交叉点
            int start = random.Next(size);
            int end = random.Next(start, size);

            // 从parent1复制一段
            for (int i = start; i <= end; i++)
            {
                childCities.Add(parent1.Cities[i]);
            }

            // 从parent2填充剩余城市
            int currentPos = 0;
            for (int i = 0; i < size; i++)
            {
                if (currentPos == start)
                {
                    currentPos = end + 1;
                }

                var city = parent2.Cities[i];
                if (!childCities.Contains(city))
                {
                    if (currentPos >= childCities.Count)
                    {
                        childCities.Add(city);
                    }
                    else
                    {
                        childCities.Insert(currentPos, city);
                    }
                    currentPos++;
                }
            }

            // 检查生成的子代是否有效
            if (childCities.Count != size || childCities.Distinct().Count() != size)
            {
                // 如果无效，返回父代1的副本
                return new Route(new List<City>(parent1.Cities));
            }

            return new Route(childCities);
        }

        private void Mutate(Route route)
        {
            if (route == null || route.Cities == null || route.Cities.Count < 2)
                return;

            // 交换变异
            int idx1 = random.Next(route.Cities.Count);
            int idx2;
            do
            {
                idx2 = random.Next(route.Cities.Count);
            } while (idx1 == idx2);

            route.SwapCities(idx1, idx2);
        }

        private void SortPopulation()
        {
            if (Population != null)
            {
                Population = Population.OrderBy(r => r.Distance).ToList();
            }
        }

        public bool CheckStagnation()
        {
            if (History.Count < StagnationLimit)
                return false;

            // 检查最近StagnationLimit代是否没有改善
            double recentBest = History[History.Count - StagnationLimit].BestDistance;
            double currentBest = BestRoute.Distance;

            // 如果最近StagnationLimit代都没有改善（改善小于0.1%），认为停滞
            return Math.Abs(currentBest - recentBest) / recentBest < 0.001;
        }
    }

    public class GenerationRecord
    {
        public int Generation { get; set; }       //代
        public double BestDistance { get; set; }  //最优的距离
        public double AverageDistance { get; set; }  //平均距离
        public double WorstDistance { get; set; }  //最差距离
        public double TotalDistance { get; set; }   //总距离 - 新增
        public double BestFitness { get; set; }     //最佳适应度 - 新增
        public int FeasibleCount { get; set; }     //可行解数量
        public double AverageOrdersPerRider { get; set; }  //每个骑手的平均订单
    }
}
