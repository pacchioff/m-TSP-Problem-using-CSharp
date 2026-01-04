using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace 遗传算法解决单商旅问题
{
    public class Rider
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public double MaxWeight { get; set; }     // 最大载重量（kg）
        public double MaxVolume { get; set; }     // 最大载货体积（m³）
        public List<City> AssignedOrders { get; set; }  // 分配的订单

        // 骑手能力差异：有些骑手可以载更多，有些速度更快
        public double SpeedFactor { get; set; } = 1.0;  // 速度系数（1.0为正常）

        // 统计当前分配的负载
        public double CurrentWeight { get; set; }
        public double CurrentVolume { get; set; }

        public Rider(int id, double maxWeight, double maxVolume, string name = "")
        {
            Id = id;
            MaxWeight = maxWeight;
            MaxVolume = maxVolume;
            Name = string.IsNullOrEmpty(name) ? $"骑手{id + 1}" : name;
            AssignedOrders = new List<City>();
            CurrentWeight = 0;
            CurrentVolume = 0;
        }

        // 检查是否可以添加订单
        public bool CanAddOrder(City order)
        {
            return (CurrentWeight + order.Weight <= MaxWeight) &&
                   (CurrentVolume + order.Volume <= MaxVolume);
        }

        // 添加订单
        public bool AddOrder(City order)
        {
            if (CanAddOrder(order))
            {
                AssignedOrders.Add(order);
                CurrentWeight += order.Weight;
                CurrentVolume += order.Volume;
                return true;
            }
            return false;
        }

        // 清空所有订单
        public void ClearOrders()
        {
            AssignedOrders.Clear();
            CurrentWeight = 0;
            CurrentVolume = 0;
        }

        // 获取负载使用率（用于评估平衡性）
        public double GetWeightUtilization()
        {
            return MaxWeight > 0 ? CurrentWeight / MaxWeight : 0;
        }

        public double GetVolumeUtilization()
        {
            return MaxVolume > 0 ? CurrentVolume / MaxVolume : 0;
        }

        // 获取综合利用率（取重量和体积利用率的最大值）
        public double GetUtilization()
        {
            return Math.Max(GetWeightUtilization(), GetVolumeUtilization());
        }

        public override string ToString()
        {
            return $"{Name}: 重量{CurrentWeight:F1}/{MaxWeight:F1}kg, 体积{CurrentVolume:F2}/{MaxVolume:F2}m³, 利用率{GetUtilization():P0}";
        }
    }
}