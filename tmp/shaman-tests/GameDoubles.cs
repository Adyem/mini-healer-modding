using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;

namespace UnityEngine
{
    class Sprite { }
    static class Time { public static float deltaTime; }
    static class Random { public static float value = 1; }
}

namespace HarmonyLib
{
    class HarmonyPatch : Attribute { public HarmonyPatch(Type type = null, string method = null) {} }
    class HarmonyPostfix : Attribute {}
    class HarmonyPrefix : Attribute {}
    class HarmonyTranspiler : Attribute {}
    class CodeInstruction(OpCode code, object value)
    {
        public OpCode opcode = code;
        public object operand = value;
        public bool Calls(MethodInfo method) => Equals(operand, method);
    }
    static class AccessTools
    {
        public static FieldInfo[] GetDeclaredFields(Type type) => type.GetFields();
        public static MethodInfo Method(Type type, string name, Type[] args = null) =>
            type.GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Public);
    }
}

class Talent { public int maxLevel; public enum ClassType { Druid, Priest, Occultist, Ascension, None, Paladin } }
class TalentData { public Dictionary<string,Talent> talentsMap = new(); }
class TalentDataController { public static TalentDataController TDM = new(); public TalentData talentData = new(); }
class ArtifactAttribute
{
    public enum AttriubteType
    {
        INCREASE_HEALPOWER_FLAT,
        INCREASE_MANA_FLAT,
        INCREASE_MANA_REGEN_PERCENT,
        INCREASE_ALL_HP_FLAT,
        INCREASE_HEALER_HP_FLAT,
        INCREASE_HEALER_ATT_SPD_PERCENT,
        INCREASE_HEALER_LIGHTNING_DAMAGE_FLAT,
        INCREASE_ALL_LIGHTNING_DAMAGE_FLAT,
        INCREASE_ALL_HP_PERCENT,
        INCREASE_HEALPOWER_PERCENT,
        INCREASE_MANA_PERCENT,
        INCREASE_HEALER_HP_PERCENT
    }
}
class TalentMasteryAttribute { public ArtifactAttribute.AttriubteType attriubteType; public float number; public string postText; }
class SkillSetupUIMananger {}
namespace MiniHealerImprovementMod
{
class TotemHud
{
    public static Totem Visible;
    public static int Flashes;
    public void Show(BattleManager battle, TotemRules rules) => Visible = rules.Active;
    public void Refresh(TotemRules rules) => Visible = rules.Active;
    public void Flash() => Flashes++;
    public void Hide() => Visible = Totem.None;
}
class ShamanTalents
{
    public static Dictionary<string,int> Ranks = new();
    public static int Rank(string key) => Ranks.GetValueOrDefault(key);
    public static IEnumerable<Talent> Create(TalentData data) => Array.Empty<Talent>();
}
}
class ShamanIcons
{
    public static Sprite Spell(string key) => new();
    public static Sprite ClassIcon() => new();
}
class SkillData
{
    public Skill[] Skills = [new("LESSER_HEAL"), new("RESTORATION_TOTEM")];
    public Dictionary<string,Skill> skillsMap;
    public SkillData() => skillsMap = Skills.ToDictionary(s => s.Key);
}
class SkillDataController { public SkillData skillData = new(); }
enum Tag { SKILL_MANA, SKILL_DURATION, SKILL_BUFF, SKILL_Lightning, SKILL_HEALING, SKILL_HEAL_OVER_TIME, SKILL_AREA_OF_EFFECT }
class Skill
{
    public float duration, durationMulti;
    public bool isHealingspell;
    public Tag[] tags;
    public string Key, SkillName, Description, ShortDescription;
    public bool canCriticallyHeal, useImgResourcePath, isBase, isLocked, isCastable, canCooldown;
    public Sprite Icon;
    public Talent.ClassType classType;
    public int unlockLevel, talentInvestmentPointsNeeded, manaCost;
    public List<string> requiredTalentKeys, requiredArtifactKeys;
    public float castTime, castTimePerLevel, initalCooldown, cooldownRemaining, baseCooldownWhenUsed, minimumCD;
    public Func<Skill,Character,bool,string> OnGetDetailedDesc;
    public Action<Character,List<Character>,Skill,BattleManager,object,float> OnCast;
    public Skill(string key) { Key = key; OnCast = (_,_,_,_,_,_) => throw new Exception("Inherited cast"); }
    public Skill(Skill source) { Key = source.Key; OnCast = source.OnCast; }
}
namespace UnityEngine.UI { class Image { public float fillAmount; } }
class TestIcon
{
    public TestIcon transform => this;
    public TestIcon Find(string name) => name == "RemainingTimeOverlay" ? this : null;
    public UnityEngine.UI.Image overlay = new();
    public T GetComponent<T>() where T : class => overlay as T;
    public List<string> icon_descOverride;
}
class EffectData
{
    public enum EffectType { Buff }
    public Character afflictedSource;
    public string nameOverride;
    public float maxDuration, currentDuration;
    public List<string> descriptionOverride;
    public TestIcon Tooltip;
    public Action<Character,float,TestIcon,BattleManager,EffectData> OnUpdate;
}
static class UtilsManager
{
    public static EffectData getGenericSkillEffect(Skill skill, EffectData.EffectType type, bool permanent) => new();
}
class Character(long hp, long max)
{
    private readonly List<EffectData> effects = new();
    public List<EffectData> getOngoingEffects() => effects;
    public void AddOngoingEffect(EffectData effect)
    {
        effect.Tooltip = new TestIcon { icon_descOverride = new(effect.descriptionOverride) };
        effects.Add(effect);
    }
    public void RemoveOngoingEffect(EffectData effect) => effects.Remove(effect);
    public long currentHealth = hp, maxHealth = max;
    public bool canBeHealed = true, isDead, isEnemy;
    public int heals;
    public Action<Character,DamageData> OnPartyMemberPostTakeDmg;
    public void heal(HealData data)
    {
        heals++;
        currentHealth = Math.Min(currentHealth + data.Amount, maxHealth);
    }
}
class HealData { public long Amount; public Character HealingSource; public Skill associatedSkill; public bool canCrit; }
class DamageData
{
    public enum DamageElement { Lightning }
    public DamageElement element;
    public Character DamageSource;
    public int Amount;
}
class ManaManager
{
    public int healerMaxMana = 1000, gained;
    public void addMana(int amount, bool display) => gained += amount;
}
class BattleManager
{
    public Action<BattleManager> OnBattleManagerUpdate;
    public Action<Character,Character,List<DamageData>> OnPartyMemberPreAttack;
    public ManaManager ManaManager = new();
    public Character Healer;
    public List<Character> currentCharacters = new();
    public void Advance(float time) { Time.deltaTime = time; OnBattleManagerUpdate?.Invoke(this); }
}
class PlayerDataController
{
    public static PlayerDataController PDM = new();
    public Dictionary<string,int> mastery = new(), invested = new();
    public int getCurrentTalentMasteryLevel(string id) => mastery.GetValueOrDefault(id);
    public int getTalentCurrentLevel(string id) => invested.GetValueOrDefault(id);
    public PlayerDataController currentPlayerData => this;
    public List<(Talent.ClassType classType,int level)> masteryInfo = new();
    public List<Artifact> equipment = new();
    public List<Artifact> getEquippedArtifacts(bool ignored) => equipment;
    public int level = 1;
    public int getCurrentSkillLevel(string key, bool includeBonus) => level;
}
record Artifact(string Key);
class OtherGameDataController
{
    public static int power = 1000;
    public static int getCurrentHealPower(BattleManager battle) => power;
}
class StormheartCarapaceMod { public const string StormheartCarapaceKey = "storm"; public const int TotemEffectPercent = 15; }
class ShamanGear
{
    public const string Reed="Reed", Bell="Bell", Foam="Foam", Delta="Delta", Divine="_DIVINE";
    public static int Tier(string key) => Equipped(key + Divine) ? 2 : Equipped(key) ? 1 : 0;
    public const string Gloves="gloves", Helm="helm", Ring="ring", Staff="staff", Chest="chest";
    public static bool Equipped(string key) => PlayerDataController.PDM.equipment.Any(a=>a.Key == key);
}
class MiniHealerImprovementModPlugin
{
    public static MiniHealerImprovementModPlugin LogSource = new();
    public void LogError(string message) => throw new Exception(message);
    public void LogInfo(string message) => Console.WriteLine(message);
}
class BossDataController
{
    public static BossDataController BDM = new();
    public BossDataController bossData => this;
    public Boss[] Bosses = [];
}
class BossMatLootItemInfo { public string matKey; public float weight; public int MIN_AMOUNT, MAX_AMOUNT; }
class MonsterModSaveAttribute { public int modType, quality; public float tier; }
class Difficulty
{
    public List<string> SkillList = ["fire"], context = ["intro"];
    public List<Skill> SkillListObj = [new("fire")];
    public List<int> attributeTierWeight = [1];
    public Difficulty Copy() => (Difficulty)MemberwiseClone();
}
class Boss
{
    public string Key, linkedModelBosskey;
    public List<string> depthLoot = ["original"];
    public List<BossMatLootItemInfo> uniqueMaterialLoot = [new() { weight = 1 }];
    public List<MonsterModSaveAttribute> monsterModAttributes = [new() { quality = 50 }];
    public Difficulty[] Difficulties = [new()];
    public Boss() {}
    public Boss(Boss source, bool copyEvents)
    {
        linkedModelBosskey = source.linkedModelBosskey;
        depthLoot = source.depthLoot;
        uniqueMaterialLoot = source.uniqueMaterialLoot;
        monsterModAttributes = source.monsterModAttributes;
        Difficulties = source.Difficulties.Select(d=>d.Copy()).ToArray();
    }
}
