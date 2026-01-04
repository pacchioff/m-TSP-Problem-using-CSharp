using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 遗传算法解决单商旅问题
{
    public class City
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public double X { get; set; }
        public double Y { get; set; }

        // 新增：订单信息
        public double Weight { get; set; }  // 订单重量（kg）
        public double Volume { get; set; }  // 订单体积（m³）
        public PointF ScreenPoint { get; set; }  //屏幕上的坐标点，用于GDI+的绘制

        public City(int id, double x, double y, string name = "", double weight = 0, double volume = 0)
        {
            Id = id;
            X = x;
            Y = y;
            Name = string.IsNullOrEmpty(name) ? $"City {id}" : name;
            Weight = weight;
            Volume = volume;
        }

        public override string ToString()
        {
            return $"{Id}: ({X:F2}, {Y:F2}) 重量:{Weight:F1}kg 体积:{Volume:F2}m³";
        }
    }
}