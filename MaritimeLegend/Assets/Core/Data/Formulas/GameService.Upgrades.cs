namespace MaritimeLegend.Domain {
public partial class GameService {
 public string UpgradeShip(int index){if(index<0||index>=S.ships.Count)return "船只不存在";var ship=S.ships[index];if(ship.busy)return "运输中的船只无法升级";if(ship.level>=C.balance.upgrades.shipMaxLevel)return "船只已经达到等级上限";if(S.gold<C.balance.upgrades.shipPrice)return "金币不足";S.gold-=C.balance.upgrades.shipPrice;ship.level++;return "船只等级提升，炮击伤害增加";}
 public string UpgradeStrength(int index){
  if(S.atSea||index<0||index>=S.ships.Count)return "请在船坞选择船只";
  var ship=S.ships[index];if(ship.busy)return "运输中的船只无法升级";
  if(ship.strength>=3)return "坚固度已达上限3";
  if(S.gold<C.balance.upgrades.shipPrice)return "金币不足";
  S.gold-=C.balance.upgrades.shipPrice;ship.strength++;return "坚固度提升至"+ship.strength+"，可进入深水区";
 }
 public string UpgradeCargo(int index){
  if(S.atSea||index<0||index>=S.ships.Count)return "请在船坞选择船只";
  var ship=S.ships[index];if(ship.busy)return "运输中的船只无法扩仓";
  if(ship.cargoSlotCount>=6)return "货仓已达上限6";
  if(S.gold<C.balance.upgrades.shipPrice)return "金币不足";
  S.gold-=C.balance.upgrades.shipPrice;ship.cargoSlotCount++;return "货仓扩建完成，现有"+ship.cargoSlotCount+"个货仓";
 }
 public bool FleetCanEnterDeepWater {get{foreach(var ship in S.ships)if(!ship.busy&&ship.strength<1)return false;return true;}}
 public void RewardBattleVictory(bool final){S.gold+=final?C.balance.combat.finalReward:C.balance.combat.practiceReward;Emit("battle");Gain(C.balance.skills.gunnerySkill,C.balance.combat.victoryExperience);if(final)Finish();}
}
}
