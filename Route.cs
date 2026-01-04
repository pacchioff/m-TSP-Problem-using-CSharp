using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 遗传算法解决单商旅问题
{
    //路线
    public class Route
    {
        public List<City> Cities { get; set; }
        public double Distance { get; set; }
        public double Fitness { get; set; }

        private Random random = new Random();

        public Route(List<City> cities, bool shuffle = false)
        {
            Cities = new List<City>(cities);
            if (shuffle && Cities.Count > 1)
            {
                Shuffle();
            }
        }

        public void CalculateDistance(DistanceMatrix distanceMatrix)
        {
            if (Cities == null || Cities.Count < 2)
            {
                Distance = 0;
                Fitness = 0;
                return;
            }

            Distance = 0;

            // 计算路径中所有相邻城市之间的距离
            for (int i = 0; i < Cities.Count - 1; i++)
            {
                double dist = distanceMatrix.GetDistance(Cities[i], Cities[i + 1]);
                Distance += dist;
            }

            // 加上从最后一个城市回到第一个城市的距离
            double returnDist = distanceMatrix.GetDistance(Cities[Cities.Count - 1], Cities[0]);
            Distance += returnDist;

            // 计算适应度（距离的倒数，距离越小适应度越高）
            Fitness = Distance > 0 ? 1.0 / Distance : 0;

            // 调试输出
            if (Distance == 0)
            {
                Console.WriteLine("警告：路径距离为0！");
                Console.WriteLine($"城市数量: {Cities.Count}");
                for (int i = 0; i < Cities.Count; i++)
                {
                    Console.WriteLine($"城市{i}: {Cities[i].Id} ({Cities[i].X:F2}, {Cities[i].Y:F2})");
                }
            }
        }

        private void Shuffle()
        {
            int n = Cities.Count;
            while (n > 1)
            {
                n--;
                int k = random.Next(n + 1);
                var value = Cities[k];
                Cities[k] = Cities[n];
                Cities[n] = value;
            }
        }

        public Route Clone()
        {
            var clonedRoute = new Route(new List<City>(Cities));
            // 复制距离和适应度
            clonedRoute.Distance = this.Distance;
            clonedRoute.Fitness = this.Fitness;
            return clonedRoute;
        }

        public int CityCount => Cities?.Count ?? 0;

        public City GetCity(int index)
        {
            if (Cities == null || index < 0 || index >= Cities.Count)
                return null;
            return Cities[index];
        }

        //交换城市
        public void SwapCities(int index1, int index2)
        {
            if (Cities == null || index1 < 0 || index1 >= Cities.Count ||
                index2 < 0 || index2 >= Cities.Count || index1 == index2)
                return;

            var temp = Cities[index1];
            Cities[index1] = Cities[index2];
            Cities[index2] = temp;
        }

        //是否有效，也就是查重
        public bool IsValid()
        {
            if (Cities == null || Cities.Count == 0)
                return false;

            // 检查是否有重复城市
            return Cities.Distinct().Count() == Cities.Count;
        }
    }
}
