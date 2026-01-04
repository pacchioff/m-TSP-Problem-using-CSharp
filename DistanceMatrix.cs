using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 遗传算法解决单商旅问题
{
    //距离矩阵
    public class DistanceMatrix
    {
        private double[,] _matrix;  //浮点的矩阵
        private List<City> _cities;  //城市列表

        public DistanceMatrix(List<City> cities)
        {
            _cities = cities ?? throw new ArgumentNullException(nameof(cities));
            int count = cities.Count;
            _matrix = new double[count, count];
            InitializeMatrix();
        }

        private void InitializeMatrix()  //计算出来
        {
            int count = _cities.Count;

            // 预计算所有城市对之间的距离
            for (int i = 0; i < count; i++)
            {
                for (int j = 0; j < count; j++)
                {
                    if (i == j)
                    {
                        _matrix[i, j] = 0;
                    }
                    else
                    {
                        //使用欧氏距离
                        //当然启发函数有很多
                        //例如曼哈顿距离
                        //切比雪夫距离
                        //在这里适合的还是欧式距离，在之后由我精心设计的演示图
                        double dx = _cities[i].X - _cities[j].X;
                        double dy = _cities[i].Y - _cities[j].Y;
                        _matrix[i, j] = Math.Sqrt(dx * dx + dy * dy);
                    }
                }
            }
        }

        public double GetDistance(City city1, City city2)
        {
            if (city1 == null || city2 == null)
                return 0;

            // 确保ID在有效范围内
            if (city1.Id >= 0 && city1.Id < _cities.Count &&
                city2.Id >= 0 && city2.Id < _cities.Count)
            {
                return _matrix[city1.Id, city2.Id];
            }

            // 如果ID无效，直接计算距离
            double dx = city1.X - city2.X;
            double dy = city1.Y - city2.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        public double GetDistance(int cityId1, int cityId2)
        {
            if (cityId1 >= 0 && cityId1 < _cities.Count &&
                cityId2 >= 0 && cityId2 < _cities.Count)
            {
                return _matrix[cityId1, cityId2];
            }
            return 0;
        }

        //返回只读矩阵，当然这是Java写法，正常要用 set get的
        public double[,] GetMatrix()
        {
            return _matrix;
        }

        // 计算所有城市的最小和最大坐标
        public void GetCoordinateRange(out double minX, out double maxX, out double minY, out double maxY)
        {
            minX = double.MaxValue;
            maxX = double.MinValue;
            minY = double.MaxValue;
            maxY = double.MinValue;

            foreach (var city in _cities)
            {
                if (city.X < minX) minX = city.X;
                if (city.X > maxX) maxX = city.X;
                if (city.Y < minY) minY = city.Y;
                if (city.Y > maxY) maxY = city.Y;
            }

            // 如果没有有效数据，设置默认值
            if (minX == double.MaxValue)
            {
                minX = 0;
                maxX = 100;
                minY = 0;
                maxY = 100;
            }
        }

        public void ExportToTxt(string filePath)
        {
            try
            {
                //这里就是尝试把数据写入一个文件中
                using (var writer = new StreamWriter(filePath))
                {
                    int count = _cities.Count;

                    // 写入标题
                    writer.WriteLine("城市距离矩阵");
                    writer.WriteLine(new string('-', 80));
                    writer.WriteLine();

                    // 写入城市列表
                    writer.WriteLine("城市列表:");
                    for (int i = 0; i < count; i++)
                    {
                        writer.WriteLine($"  {i,3}: {_cities[i].Name} ({_cities[i].X:F1}, {_cities[i].Y:F1})");
                    }
                    writer.WriteLine();

                    // 写入矩阵标题
                    writer.Write("      ");
                    for (int j = 0; j < Math.Min(count, 15); j++) // 最多显示15列
                    {
                        writer.Write($"{j,5} ");
                    }
                    writer.WriteLine();
                    writer.WriteLine(new string('-', 6 + Math.Min(count, 15) * 6));

                    // 写入矩阵数据
                    for (int i = 0; i < Math.Min(count, 15); i++) // 最多显示15行
                    {
                        writer.Write($"{i,4}: ");
                        for (int j = 0; j < Math.Min(count, 15); j++)
                        {
                            writer.Write($"{_matrix[i, j],5:F0} ");
                        }
                        writer.WriteLine();
                    }

                    if (count > 30)
                    {
                        writer.WriteLine($"... (只显示前15行15列，共{count}x{count}矩阵)");
                    }

                    // 写入统计信息
                    writer.WriteLine();
                    writer.WriteLine("统计信息:");
                    writer.WriteLine($"  城市总数: {count}");

                    // 计算最小、最大和平均距离
                    double min = double.MaxValue;
                    double max = double.MinValue;
                    double total = 0;
                    int pairs = 0;

                    for (int i = 0; i < count; i++)
                    {
                        for (int j = i + 1; j < count; j++)
                        {
                            double dist = _matrix[i, j];
                            if (dist < min) min = dist;
                            if (dist > max) max = dist;
                            total += dist;
                            pairs++;
                        }
                    }

                    writer.WriteLine($"  最小距离: {min:F2}");
                    writer.WriteLine($"  最大距离: {max:F2}");
                    writer.WriteLine($"  平均距离: {total / pairs:F2}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"导出距离矩阵失败: {ex.Message}");
            }
        }
    }
}
