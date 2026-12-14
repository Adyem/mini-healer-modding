using System.Reflection;
using MiniHealerImprovementMod;

static void Require(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}
static void Hook(Type type, string method, params object[] args) =>
    type.GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);

var original = new Boss { Key = "template" };
BossDataController.BDM.Bosses = [original];
ContentRegistry.RegisterBoss("variant", original.Key, boss =>
{
    boss.depthLoot.Clear();
    boss.uniqueMaterialLoot[0].weight = 7;
    boss.monsterModAttributes[0].quality = 90;
    var d = boss.Difficulties[0];
    d.SkillList.Clear();
    d.SkillListObj[0].Key = "frost";
    d.attributeTierWeight[0] = 5;
    d.context.Clear();
});
for (int i=0;i<2;i++) Hook(typeof(ContentRegistry), "AddBosses");
var variant = BossDataController.BDM.Bosses.Single(b=>b.Key == "variant");
Require(variant.linkedModelBosskey == original.Key && variant.depthLoot.Count == 0, "Variant missing");
var difficulty = original.Difficulties[0];
Require(original.depthLoot.Single()=="original" && original.uniqueMaterialLoot[0].weight == 1 &&
    original.monsterModAttributes[0].quality == 50 && difficulty.SkillList.Single()=="fire" &&
    difficulty.SkillListObj[0].Key=="fire" && difficulty.attributeTierWeight.Single()==1 &&
    difficulty.context.Single()=="intro", "Template changed");

var controller = new SkillDataController();
for (int i=0;i<2;i++) Hook(typeof(ContentRegistry), "AddSkills", controller);
var data = controller.skillData;
Require(data.Skills.Length == 10 && data.skillsMap.Count == 10, "Registry duplicated entries");
var player = PlayerDataController.PDM;
Require(Get("LINK").duration == 6 && Get("TIDE").duration == 10 &&
    Get("STREAM").duration == 20 && Get("STORM").duration == 20, "Totem durations");
var healer = new Character(100, 1000);
var ally = new Character(1400, 2000);
var dead = new Character(0, 500) { isDead = true };
var enemy = new Character(90, 100) { isEnemy = true };
var battle = new BattleManager { Healer = healer, currentCharacters = [healer, ally, dead, enemy, ally] };
Skill Get(string id) => data.skillsMap["MH_SHAMAN_" + id];
void Cast(string id)
{
    var skill = Get(id);
    skill.OnCast(healer, [ally], skill, battle, null, 0);
    if (id is "LINK" or "STREAM" or "TIDE" or "STORM")
    {
        var buff = healer.getOngoingEffects().Single(b => b.afflictedSource == healer);
        Require(buff.nameOverride == skill.SkillName && buff.currentDuration == skill.duration &&
            buff.maxDuration == skill.duration && ally.getOngoingEffects().Count == 0, "Totem buff " + id);
    }
}
foreach (var id in new[] {"TIDE","LINK"})
{
    var s = Get(id);
    Require(s.minimumCD == 150 && s.baseCooldownWhenUsed == 150 && s.canCooldown, "Emergency cooldown");
}
player.masteryInfo.Add((Shaman.Type, 2));
player.equipment.Add(new("storm"));
ShamanTalents.Ranks["CARVING"] = 1;
Require(Get("LINK").OnGetDetailedDesc(Get("LINK"),healer,false).Contains("Totem Effect: +20%"), "Scaling label");
Cast("LINK");
Require(TotemHud.Visible == Totem.SpiritLink, "Link HUD missing");
Require(healer.currentHealth == 740 && ally.currentHealth == 1240, "Link must share before healing");
Require(dead.currentHealth == 0 && enemy.currentHealth == 90, "Invalid target");
for(int tick=1;tick<=6;tick++)
{
    healer.currentHealth -= 120;
    var before = healer.currentHealth;
    battle.Advance(.75f);
    Require(healer.currentHealth == before, "Early link");
    battle.Advance(.25f);
    Require(healer.currentHealth == 680 && ally.currentHealth == 1300, "Link must equalize then heal both for 60");
}
Require(healer.heals==7 && ally.heals==7, "Expected initial heal and six smaller heals");
Require(TotemHud.Visible == Totem.None && TotemHud.Flashes == 6, "Link HUD pulses or expiry");
Require(healer.getOngoingEffects().Count == 0, "Link buff expiry");
healer.currentHealth = 200;
battle.Advance(1);
Require(healer.currentHealth == 200, "Expired link persisted");
OtherGameDataController.power = 500;
ShamanTalents.Ranks["LINK"] = 1;
player.level = 6;
ally.currentHealth = 400;
Cast("LINK");
Require(healer.currentHealth == 358 && ally.currentHealth == 558, "Link power, talent and level scaling");
ally.isDead = true;
battle.Advance(1);
Require(healer.currentHealth == 398 && ally.currentHealth == 558, "Single survivor tick");
ally.isDead = false;
OtherGameDataController.power = 1000;
player.level = 1;
healer.currentHealth = 200;
ally.currentHealth = 1000;
var beforeTide = TotemHud.Flashes;
Cast("TIDE");
Require(TotemHud.Visible == Totem.ManaTide, "Mana Tide HUD");
battle.Advance(10);
Require(healer.currentHealth == 200 && ally.currentHealth == 1000, "Replaced link persisted");
Require(battle.ManaManager.gained == 240, "Mana Tide scaling");
Require(TotemHud.Flashes == beforeTide + 5, "Mana HUD pulses");
Cast("STREAM");
battle.Advance(2);
Require(TotemHud.Visible == Totem.HealingStream && TotemHud.Flashes == beforeTide + 6, "Stream HUD");
Require(healer.currentHealth == 680, "Stream scaling");
var streamBuff = healer.getOngoingEffects().Single();
streamBuff.OnUpdate(healer, .5f, streamBuff.Tooltip, battle, streamBuff);
Require(streamBuff.currentDuration == 18 && streamBuff.Tooltip.icon_descOverride.Last().EndsWith("18s") &&
    Math.Abs(streamBuff.Tooltip.overlay.fillAmount - .1f) < .001f, "Buff countdown");
var unrelated = new EffectData { descriptionOverride = new() };
healer.AddOngoingEffect(unrelated);
Cast("STORM");
Require(!healer.getOngoingEffects().Contains(streamBuff), "Old buff persisted");
var hits = new List<DamageData>();
battle.OnPartyMemberPreAttack(healer,enemy,hits);
Require(hits.Single().Amount == 240, "Stormlash scaling");
Require(TotemHud.Visible == Totem.Stormlash && TotemHud.Flashes == beforeTide + 7, "Storm HUD replacement");
battle.Advance(4);
Require(healer.currentHealth == 680, "Replaced stream healed");
Cast("EARTH");
Require(Shaman.Protected(battle,ally), "Missing Earth Shield");
for(int n=0;n<5;n++) ally.OnPartyMemberPostTakeDmg(ally,new() { Amount=1 });
Require(!Shaman.Protected(battle,ally), "Shield did not expire");
ally.currentHealth = 100;
Cast("RIPTIDE");
battle.Advance(8);
Require(ally.currentHealth==1500, "Riptide healing");
ally.currentHealth = 100;
Cast("CHAIN");
Require(ally.currentHealth==1100 && healer.currentHealth==1000, "Chain bounce");
player.level=6;
ally.currentHealth = 100;
Cast("WAVE");
Require(ally.currentHealth==1640, "Upgraded Wave");
player.level = 1;
player.masteryInfo.Clear();
player.equipment.Clear();
ShamanTalents.Ranks.Clear();
void Master(string key, int max = 3)
{
    var id = "MH_SHAMAN_TALENT_" + key;
    var rows = ShamanMasteries.For(key);
    Require(rows.Length == max && rows.Last().postText.Length > 0, key + " mastery text");
    TalentDataController.TDM.talentData.talentsMap[id] = new Talent { maxLevel = max };
    player.mastery[id] = max;
    player.invested[id] = max - 1;
    Require(!ShamanMasteries.Active(key), key + " talent gate");
    player.invested[id] = max;
    player.mastery[id]--;
    Require(!ShamanMasteries.Active(key), key + " mastery gate");
    player.mastery[id]++;
}
void ResetHealth() => healer.currentHealth = ally.currentHealth = 100;
ResetHealth();
Master("WAVE");
Cast("WAVE");
Require(healer.currentHealth == 380, "Wave splash");
ResetHealth();
Master("CHAIN");
Master("REACH", 1);
Cast("CHAIN");
Require(healer.currentHealth == 1000 && ally.currentHealth == 1350, "Chain return and full bounce");
ResetHealth();
Master("RIPTIDE");
Master("FLOW", 2);
Cast("RIPTIDE");
Cast("RIPTIDE");
Require(ally.currentHealth == 1500, "Riptide recast");
battle.Advance(8);
Require(healer.currentHealth == 300, "Riptide final echo");
ResetHealth();
Master("EARTH");
Cast("EARTH");
for (int i=1;i<=5;i++)
{
    ally.OnPartyMemberPostTakeDmg(ally,new() { Amount=1 });
    Require(healer.currentHealth == (i==5 ? 300 : 100), "Shield last charge");
}
Master("STORM");
Cast("STORM");
for (int i=1;i<=5;i++)
{
    hits.Clear();
    battle.OnPartyMemberPreAttack(healer,enemy,hits);
    Require(hits.Single().Amount == (i==4 ? 400 : 200), "Fourth hit");
}
ResetHealth();
Master("STREAM");
Cast("STREAM");
battle.Advance(2);
Require(ally.currentHealth == 900, "Stream opener");
battle.Advance(2);
Require(healer.currentHealth == 500, "Normal second pulse");
ResetHealth();
Master("TIDE");
Cast("TIDE");
battle.Advance(2);
Require(ally.currentHealth == 250, "Tide heal");
ResetHealth();
Master("LINK");
Cast("LINK");
Require(ally.currentHealth + healer.currentHealth == 1000, "Link emergency healing");
battle.Advance(1);
Require(ally.currentHealth + healer.currentHealth == 1200, "Link emergency repeat");
battle.Advance(1);
Require(ally.currentHealth + healer.currentHealth == 1300, "Link threshold");
ResetHealth();
Master("RECALL");
Cast("STORM");
Require(ally.currentHealth == 400, "Recall heal");
battle.Advance(21);
ResetHealth();
Master("ANCESTORS");
ShamanTalents.Ranks["ANCESTORS"] = 3;
Cast("STREAM");
Require(ally.currentHealth == 1300 && healer.currentHealth == 700, "Awakening echo");
Console.WriteLine("Passed: 12 mastery perks, rank gates and perk labels.");
Hook(typeof(Shaman), "Clear", battle);
Require(TotemHud.Visible == Totem.None, "HUD survived battle cleanup");
Require(healer.getOngoingEffects().Single() == unrelated, "Buff cleanup affected another effect");
ShamanTalents.Ranks.Clear();
player.mastery.Clear();
player.invested.Clear();
foreach (bool divine in new[] { false, true })
{
    healer = new Character(100, 50000);
    ally = new Character(100, 50000);
    var third = new Character(100, 50000);
    battle = new BattleManager { Healer = healer, currentCharacters = [healer, ally, third] };
    void Equip(string item)
    {
        player.equipment.Clear();
        player.equipment.Add(new(item + (divine ? ShamanGear.Divine : "")));
    }
    Equip(ShamanGear.Reed);
    Cast("WAVE");
    Cast("WAVE");
    Require(battle.ManaManager.gained == 0, "Early mana refund");
    Cast("WAVE");
    Require(battle.ManaManager.gained == (divine ? 20 : 10) && healer.currentHealth == (divine ? 800 : 100), "Reedsong");
    Equip(ShamanGear.Bell);
    Cast("STREAM");
    var baseline = ally.currentHealth;
    battle.Advance(6);
    Require(ally.currentHealth == baseline + (divine ? 250 : 100), "Springbell");
    battle.Advance(14);
    Equip(ShamanGear.Foam);
    Cast("RIPTIDE");
    baseline = ally.currentHealth;
    for (var n = 0; n < 4; n++) Cast("WAVE");
    Require(ally.currentHealth == baseline + 6400, "Seafoam bonus ticks");
    battle.Advance(20);
    Require(ally.currentHealth == baseline + 6400 + (divine ? 1400 : 800), "Seafoam extension cap");
    Equip(ShamanGear.Delta);
    Cast("RIPTIDE");
    battle.Advance(3);
    Cast("CHAIN");
    var total = healer.currentHealth + third.currentHealth;
    battle.Advance(1);
    Require(healer.currentHealth + third.currentHealth == total + (divine ? 400 : 200), "Delta timing");
    battle.Advance(8);
    Require(healer.currentHealth + third.currentHealth == total + (divine ? 1200 : 600), "Delta expiration");
    Hook(typeof(Shaman), "Clear", battle);
}
Console.WriteLine("Passed: four starter items and four Divine effects.");
Require(battle.OnBattleManagerUpdate == null && battle.OnPartyMemberPreAttack == null, "Battle cleanup");
Console.WriteLine("Passed: boss isolation, registry idempotence, all eight spells, scaling, cooldown settings and cleanup.");
