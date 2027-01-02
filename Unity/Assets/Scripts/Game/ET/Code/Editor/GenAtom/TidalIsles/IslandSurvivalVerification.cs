using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ET.Client
{
    // 使用运行时加载的 Luban 二进制数据。所有操作均在独立角色上执行。
    public static class IslandSurvivalVerification
    {
        private const string Menu = "ET/GenAtom/Tidal Isles/Verify survival";

        [MenuItem(Menu, true)]
        private static bool Ready() => EditorApplication.isPlaying && Tables.Instance?.DTIslandHero?.DataList != null;

        [MenuItem(Menu)]
        public static void Verify()
        {
            var tables = Tables.Instance;
            int recipes = 0, gear = 0, checks = 0;
            void Check(bool match, string message)
            {
                if (!match) throw new InvalidOperationException($"[IslandSurvival] {message}");
                checks++;
            }
            IslandSurvivor Start(string name) => IslandSurvival.Begin(tables.DTIslandHero.Get(name), default, true);
            DRIslandItem Item(string id) => tables.DTIslandItem.Get(id);

            foreach (var hero in tables.DTIslandHero.DataList)
            {
                var player = Start(hero.Id);
                Check(player.Health > 0 && player.Hunger > 0 && player.Sanity > 0, hero.Id);
                foreach (var pair in hero.Start)
                {
                    Check(pair.Value > 0 && player.Quantity(pair.Key) == pair.Value, $"初始物品 {hero.Id}/{pair.Key}");
                    if (Item(pair.Key).Life > 0) Check(player.Worn.Wearing(pair.Key), $"初始装备 {hero.Id}/{pair.Key}");
                }
            }

            foreach (var item in tables.DTIslandItem.DataList)
            {
                bool wearable = item.Kind is "Hand" or "Head" or "Body";
                Check(wearable == (item.Life > 0), $"装备类型 {item.Id}");
                if (wearable) gear++;
                if (item.Cost.Count == 0) continue;
                recipes++;
                var player = Start("lin");
                player.Counts.Clear();
                player.Durability.Clear();
                player.Worn.Head = player.Worn.Body = player.Worn.Hand = null;
                foreach (var pair in item.Cost)
                {
                    Check(pair.Value > 0 && pair.Key != item.Id && Item(pair.Key).Life == 0, $"制作材料 {item.Id}/{pair.Key}");
                    player.Counts[pair.Key] = pair.Value;
                }
                Check(player.CanCraft(item), $"配方 {item.Id}");
                player.Craft(item);
                Check(player.Quantity(item.Id) == 1 && player.Counts.Count == 1, $"合成或扣料 {item.Id}");
                if (!wearable) continue;
                player.Use(item);
                Check(player.Worn.Wearing(item.Id) && player.Durability[item.Id] == item.Life, $"装备 {item.Id}");
                player.Use(item);
                Check(!player.Worn.Wearing(item.Id) && player.Quantity(item.Id) == 1, $"卸下 {item.Id}");
            }

            // 从空手可得的资源开始，逐步解锁工具、采集和合成，检测无法获得的配方或循环依赖。
            var reachable = new HashSet<string>();
            int prior;
            do
            {
                prior = reachable.Count;
                foreach (var rule in tables.DTIslandGather.DataList)
                {
                    if (!string.IsNullOrEmpty(rule.Tool) && !reachable.Contains(rule.Tool)) continue;
                    foreach (var pair in rule.Loot) reachable.Add(pair.Key);
                }
                foreach (var item in tables.DTIslandItem.DataList)
                {
                    bool unlocked = item.Cost.Count > 0;
                    foreach (var pair in item.Cost) unlocked &= reachable.Contains(pair.Key);
                    if (unlocked) reachable.Add(item.Id);
                }
            } while (prior != reachable.Count);
            foreach (var item in tables.DTIslandItem.DataList) Check(reachable.Contains(item.Id), $"无法获得 {item.Id}");

            foreach (var rule in tables.DTIslandGather.DataList)
            {
                Check(Enum.TryParse(rule.Id, out TidalKind kind) && IslandSurvival.Rule(kind)?.Id == rule.Id, $"物种 {rule.Id}");
                Check(rule.Loot.Count > 0 && rule.Renew >= 0 && rule.Damage >= 0, $"采集参数 {rule.Id}");
                if (!string.IsNullOrEmpty(rule.Tool)) Check(Item(rule.Tool).Kind == "Hand", $"采集工具 {rule.Id}");
                foreach (var pair in rule.Loot) Check(pair.Value > 0 && tables.DTIslandItem.DataMap.ContainsKey(pair.Key), $"采集产物 {rule.Id}/{pair.Key}");
            }

            var lin = Start("lin");
            var axe = Item("axe");
            var palm = IslandSurvival.Rule(TidalKind.Palm);
            var sprout = IslandSurvival.Rule(TidalKind.Sprout);
            lin.Harvest(1, palm);
            Check(lin.Quantity("wood") == 0 && lin.Harvested.Count == 0, "无工具时不结算");
            lin.Craft(axe);
            lin.Use(axe);
            Check(lin.Quantity("twig") == 1 && lin.Quantity("flint") == 1 && lin.Worn.Hand == "axe", "石斧制作装备");
            lin.Craft(axe);
            Check(lin.Quantity("axe") == 1 && lin.Quantity("flint") == 1 && lin.Quantity("twig") == 1, "材料不足不扣料");
            lin.Harvest(1, palm);
            lin.Harvest(1, palm);
            Check(lin.Quantity("wood") == 2 && lin.Quantity("coconut") == 2 && lin.Durability["axe"] == axe.Life - 1, "单次采集结算");
            lin.Use(axe);
            lin.Use(axe);
            Check(lin.Durability["axe"] == axe.Life - 1, "重新装备保留磨损");
            lin.Harvest(2, sprout);
            Check(lin.Quantity("twig") == 1 + sprout.Loot["twig"] + 1, "林芽采集加成");
            lin.Age = sprout.Renew;
            Check(lin.Renew() && !lin.Harvested.ContainsKey(2) && lin.Harvested.ContainsKey(1), "到期采集点单独再生");
            lin.Craft(axe);
            lin.Durability["axe"] = 1;
            lin.Harvest(3, palm);
            Check(lin.Quantity("axe") == 1 && lin.Worn.Hand == "axe" && lin.Durability["axe"] == axe.Life, "损坏后启用备用工具");
            lin.Durability["axe"] = 1;
            lin.Harvest(4, palm);
            Check(lin.Worn.Hand == null && !lin.Durability.ContainsKey("axe") && lin.Quantity("axe") == 0, "最后一把工具损坏");
            lin.Harvest(5, IslandSurvival.Rule(TidalKind.Chest));
            lin.Age = IslandSurvival.Day * 4;
            lin.Renew();
            Check(lin.Harvested.Count == 1 && lin.Harvested.ContainsKey(5), "宝箱不再生");

            var yan = Start("yan");
            Check(yan.Durability["axe"] == axe.Life * 1.5f, "岩叔工具加成");
            foreach (string id in new [] { "garland", "helm", "vest", "spear" })
            {
                var item = Item(id);
                foreach (var cost in item.Cost) yan.Counts[cost.Key] = cost.Value;
                yan.Craft(item);
                yan.Use(item);
            }
            Check(yan.Worn.Head == "helm" && yan.Worn.Body == "vest" && yan.Worn.Hand == "spear" &&
                yan.Quantity("garland") == 1 && yan.Quantity("axe") == 1, "装备挂点互斥且不丢失旧装备");
            yan.Harvest(1, IslandSurvival.Rule(TidalKind.Crab));
            Check(yan.Hero.Health - yan.Health == 2 && yan.Pose == IslandPose.Hurt &&
                yan.Durability["helm"] < Item("helm").Life && yan.Durability["vest"] < Item("vest").Life, "护甲减伤和磨损");

            var lan = Start("lan");
            lan.Age = IslandSurvival.Night;
            lan.Advance(1);
            Check(lan.Sanity == lan.Hero.Sanity && lan.Durability["lamp"] == Item("lamp").Life - 1, "提灯夜间保护");
            lan.Use(Item("lamp"));
            lan.Advance(1);
            Check(lan.Sanity < lan.Hero.Sanity && lan.Hero.Sanity - lan.Sanity < .2f &&
                lan.Durability["lamp"] == Item("lamp").Life - 1, "澜星夜间加成和收灯");
            var su = Start("su");
            su.Health -= 40;
            su.Hunger -= 70;
            su.Use(Item("soup"));
            Check(su.Health == su.Hero.Health - 18 && su.Hunger == su.Hero.Hunger - 14 && su.ActionItem == "soup" &&
                su.Pose == IslandPose.Eat && su.Quantity("soup") == 0, "苏禾进食和恢复");
            su.Counts["bloom"] = 2;
            su.Craft(Item("salve"));
            su.WorkTime = IslandSurvival.WorkDuration;
            su.Target = 4;
            su.Use(Item("salve"));
            Check(su.Pose == IslandPose.Treat && su.ActionItem == "salve" && su.Quantity("salve") == 0 &&
                su.Health == su.Hero.Health && su.WorkTime == 0 && su.Target == -1, "药膏治疗、生命上限与采集中断");

            var withPack = Start("lin");
            var withoutPack = Start("lin");
            withPack.Counts["rope"] = 2;
            withPack.Craft(Item("pack"));
            withPack.Use(Item("pack"));
            withPack.Advance(8);
            withoutPack.Advance(8);
            Check(Mathf.Abs((withPack.Hero.Hunger - withPack.Hunger) - .75f * (withoutPack.Hero.Hunger - withoutPack.Hunger)) < .001f,
                "行旅背包降低四分之一消耗");
            var torch = Item("torch");
            withoutPack.Craft(torch);
            withoutPack.Use(torch);
            withoutPack.Age = IslandSurvival.Night;
            withoutPack.Durability[torch.Id] = .5f;
            withoutPack.Advance(.5f);
            Check(withoutPack.Worn.Hand == null && withoutPack.Quantity(torch.Id) == 0 && !withoutPack.Durability.ContainsKey(torch.Id),
                "火把燃尽后自动卸下");
            withoutPack.Sanity = 0;
            withoutPack.Use(Item("garland"));
            withoutPack.Advance(1);
            Check(withoutPack.Health < withoutPack.Hero.Health, "精神耗尽扣血");
            su.Hunger = 0;
            float before = su.Health;
            su.Advance(1);
            Check(su.Health < before, "饥饿扣血");
            su.Health = 1;
            su.Advance(1);
            Check(su.Health == 0 && !su.CanCraft(axe) && su.Requirement(0, sprout) != null, "死亡停止操作");
            Debug.Log($"[IslandSurvival] PASS checks={checks} heroes={tables.DTIslandHero.DataList.Count} " +
                $"items={tables.DTIslandItem.DataList.Count} recipes={recipes} gear={gear} gather={tables.DTIslandGather.DataList.Count}");
        }
    }
}
