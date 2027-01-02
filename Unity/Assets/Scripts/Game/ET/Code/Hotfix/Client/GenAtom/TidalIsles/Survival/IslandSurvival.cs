using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace ET.Client
{
    public static class IslandSurvival
    {
        public const float Day = IslandClimate.DaySeconds;
        public const float Dusk = Day * .60f;
        public const float Night = Day * .75f;
        public const float WorkDuration = .82f;

        public static IslandSurvivor Begin(DRIslandHero hero, float2 position, bool survival = false)
        {
            var p = new IslandSurvivor
            {
                Hero = hero, Health = hero.Health, Hunger = hero.Hunger, Sanity = hero.Sanity, Position = position, Survival = survival
            };
            foreach (var pair in hero.Start)
            {
                DRIslandItem item = Tables.Instance.DTIslandItem.Get(pair.Key);
                p.Add(item, pair.Value);
                if (item.Life > 0) p.Worn.Toggle(item);
            }
            return p;
        }

        public static int Quantity(this IslandSurvivor p, string id) => p.Counts.TryGetValue(id, out int n) ? n : 0;

        public static float Capacity(this DRIslandHero hero, DRIslandItem item) =>
            item.Kind == "Hand" && item.Light == 0 ? math.ceil(item.Life * hero.ToolLife) : item.Life;

        public static bool Wearing(this IslandOutfit outfit, string id) =>
            id != null && (id == outfit.Head || id == outfit.Hand || id == outfit.Body);

        public static void Toggle(this IslandOutfit outfit, DRIslandItem item)
        {
            string next = outfit.Wearing(item.Id) ? null : item.Id;
            switch (item.Kind)
            {
                case "Head": outfit.Head = next; break;
                case "Hand": outfit.Hand = next; break;
                case "Body": outfit.Body = next; break;
            }
        }

        internal static void Add(this IslandSurvivor p, DRIslandItem item, int qty)
        {
            int count = p.Quantity(item.Id);
            if (count == 0 && item.Life > 0) p.Durability[item.Id] = p.Hero.Capacity(item);
            p.Counts[item.Id] = count + qty;
        }

        internal static void Take(this IslandSurvivor p, string id, int count)
        {
            int left = p.Quantity(id) - count;
            if (left > 0) p.Counts[id] = left;
            else p.Counts.Remove(id);
        }

        // 相同装备共用一个物品格，磨损只记在当前使用的那一件上。换下再穿不会恢复耐久。
        private static bool Wear(this IslandSurvivor p, DRIslandItem item, float amount)
        {
            if (item == null || amount <= 0) return false;
            float left = p.Durability[item.Id] - amount;
            if (left > 0)
            {
                p.Durability[item.Id] = left;
                return false;
            }
            p.Take(item.Id, 1);
            if (p.Quantity(item.Id) == 0)
            {
                p.Worn.Toggle(item);
                p.Durability.Remove(item.Id);
            }
            else p.Durability[item.Id] = p.Hero.Capacity(item);
            return true;
        }

        public static bool CanCraft(this IslandSurvivor p, DRIslandItem item)
        {
            if (item.Cost.Count == 0 || p.Health <= 0) return false;
            foreach (var pair in item.Cost)
            {
                if (p.Quantity(pair.Key) < pair.Value) return false;
            }
            return true;
        }

        public static string Craft(this IslandSurvivor p, DRIslandItem item)
        {
            if (!p.CanCraft(item)) return "材料不足";
            foreach (var pair in item.Cost) p.Take(pair.Key, pair.Value);
            p.Add(item, 1);
            return $"制成了{item.Name}";
        }

        public static IslandPose UsePose(this DRIslandItem item) => item.Kind switch
        {
            "Food" => IslandPose.Eat,
            "Remedy" => IslandPose.Treat,
            _ => IslandPose.Gather
        };

        public static string Use(this IslandSurvivor p, DRIslandItem item)
        {
            if (p.Health <= 0 || p.Quantity(item.Id) <= 0) return "行囊中没有这件物品";
            if (item.Life > 0)
            {
                p.Worn.Toggle(item);
                return p.Worn.Wearing(item.Id) ? $"已装备{item.Name}" : $"已卸下{item.Name}";
            }
            if (item.Kind != "Food" && item.Kind != "Remedy") return "可用作制作材料";
            p.Take(item.Id, 1);
            int heal = item.Health + (item.Kind == "Food" ? p.Hero.MealHeal : 0);
            p.Health = math.clamp(p.Health + (p.Survival ? heal : math.max(0, heal)), 0, p.Hero.Health);
            p.Hunger = math.clamp(p.Hunger + (p.Survival ? item.Hunger : math.max(0, item.Hunger)), 0, p.Hero.Hunger);
            p.Sanity = math.clamp(p.Sanity + (p.Survival ? item.Sanity : math.max(0, item.Sanity)), 0, p.Hero.Sanity);
            p.WorkTime = 0;
            p.Target = -1;
            p.Moving = false;
            p.ActionItem = item.Id;
            p.Pose = item.UsePose();
            p.ActionTime = 1;
            return $"已使用{item.Name}";
        }

        public static DRIslandItem Gear(string id) => id == null ? null : Tables.Instance.DTIslandItem.Get(id);

        // 快捷键优先使用已有火把。行囊手动换装时不自动切回之前的工具。
        public static string ToggleTorch(this IslandSurvivor p)
        {
            const string id = IslandSurvivor.TorchId;
            if (p.Health <= 0 || p.WorkTime > 0 || p.Target >= 0 || p.ActionTime > 0) return "请先完成当前动作";
            if (p.Worn.Hand == id)
            {
                p.Use(Gear(id));
                if (p.StowedHand != null && p.Quantity(p.StowedHand) > 0) p.Use(Gear(p.StowedHand));
                p.StowedHand = null;
                return "已收起火把";
            }
            var torch = Gear(id);
            bool make = p.Quantity(id) == 0;
            if (make)
            {
                if (!p.CanCraft(torch)) return "火把材料不足，按 B 查看配方";
                p.Craft(torch);
            }
            p.StowedHand = p.Worn.Hand;
            p.Use(torch);
            return make ? "已制作并举起松脂火把" : "已举起松脂火把";
        }

        public static string Advance(this IslandSurvivor p, float dt)
        {
            if (p.Health <= 0 || dt <= 0) return null;
            p.Age += dt;
            p.Climate.Tick(dt);
            // 自由模式保留昼夜、动作和资源再生，冻结生存消耗与被动装备磨损。
            if (!p.Survival) return null;
            var head = Gear(p.Worn.Head);
            var body = Gear(p.Worn.Body);
            var hand = Gear(p.Worn.Hand);
            p.Site.Burn(dt);
            bool carryingLight = hand.HandRange() > 0;
            IslandPhase period = p.Period();
            bool lit = carryingLight || period != IslandPhase.Day && p.Site.Firelit(p.Position);
            float hunger = p.Hero.FoodPerDay * (p.Worn.Body == "pack" ? .75f : 1) / Day;
            if (p.Pose == IslandPose.Run) hunger *= 1.45f;
            p.Hunger = math.max(0, p.Hunger - hunger * dt);
            float calm = (head?.Calm ?? 0) + (body?.Calm ?? 0);
            if (period == IslandPhase.Night && !lit) calm -= p.Hero.NightLoss / p.NightSeconds();
            else if (period == IslandPhase.Dusk && !lit) calm -= .08f;
            p.Sanity = math.clamp(p.Sanity + calm * dt, 0, p.Hero.Sanity);
            float damage = (p.Hunger <= 0 ? 1.8f : 0) + (p.Sanity <= 0 ? .75f : 0);
            p.Health = math.max(0, p.Health - dt * damage);
            string broken = null;
            if (carryingLight && p.Wear(hand, dt))
            {
                if (p.Worn.Hand == null) p.StowedHand = null;
                broken = hand.Name;
            }
            if (head != null && head.Calm > 0 && p.Wear(head, dt)) broken = head.Name;
            if (body != null && (body.Calm > 0 || body.Id == "pack") && p.Wear(body, dt)) broken = body.Name;
            return broken == null ? null : $"{broken}耗尽了耐久";
        }

        public static bool Renew(this IslandSurvivor p)
        {
            p.Renewed.Clear();
            foreach (var record in p.Harvested)
            {
                if (p.Age >= record.Value && (p.Site == null || p.CanReturn(record.Key))) p.Renewed.Add(record.Key);
            }
            foreach (int id in p.Renewed) p.Harvested.Remove(id);
            if (p.Site != null)
            {
                int restored = p.RestoreGround();
                if (restored != 0 || p.Renewed.Count != 0) p.Site.Revision++;
                return restored != 0 || p.Renewed.Count != 0;
            }
            return p.Renewed.Count > 0;
        }

        public static DRIslandGather Rule(TidalKind kind) => Tables.Instance.DTIslandGather.GetOrDefault(kind.ToString());

        public static string Requirement(this IslandSurvivor p, int index, DRIslandGather rule)
        {
            if (p.Health <= 0) return "需要重新出发";
            if (p.Harvested.ContainsKey(index)) return "这里已经采集过了";
            if (p.Site != null && p.Site.Covered[index]) return "这里已有建筑";
            if (rule == null) return "无法采集";
            if (!string.IsNullOrEmpty(rule.Tool) && rule.Tool != p.Worn.Hand)
                return $"需装备{Gear(rule.Tool).Name}";
            return null;
        }

        public static string Harvest(this IslandSurvivor p, int index, DRIslandGather rule)
        {
            string error = p.Requirement(index, rule);
            if (error != null) return error;
            p.Harvested.Add(index, rule.Renew > 0 ? p.Age + rule.Renew : float.PositiveInfinity);
            if (p.Site != null) p.Site.Revision++;
            string reward = "获得";
            foreach (var pair in rule.Loot)
            {
                DRIslandItem item = Gear(pair.Key);
                int qty = pair.Value + (rule.Pick > 0 ? p.Hero.PickBonus : 0);
                p.Add(item, qty);
                reward += $" {item.Name} ×{qty}";
            }
            if (!string.IsNullOrEmpty(rule.Tool) && p.Wear(Gear(rule.Tool), 1)) reward += " • 工具损坏";
            if (p.Survival && rule.Damage > 0)
            {
                var head = Gear(p.Worn.Head);
                var body = Gear(p.Worn.Body);
                int defense = math.min(85, (head?.Armor ?? 0) + (body?.Armor ?? 0));
                float hit = math.ceil(rule.Damage * (100 - defense) / 100f);
                p.Health = math.max(0, p.Health - hit);
                if (head != null && head.Armor > 0 && head.Calm == 0) p.Wear(head, rule.Damage);
                if (body != null && body.Armor > 0 && body.Calm == 0) p.Wear(body, rule.Damage);
                p.Pose = IslandPose.Hurt;
                p.ActionTime = .65f;
                reward += $" • 生命 -{hit:0}";
            }
            return reward;
        }
    }
}
