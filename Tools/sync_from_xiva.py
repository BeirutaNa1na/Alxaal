"""Copies the strats, marks and fight timelines from XIVA, where they are made and tested.

    python Tools/sync_from_xiva.py                 from ../XIVAutorotation
    python Tools/sync_from_xiva.py <XIVA folder>

Everything in Alxaal/Strats and Alxaal/Timelines is written by this script: change it in XIVA and run this again.
It stops when a file no longer looks the way it expects, instead of writing half of it.
"""
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
XIVA = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT.parent / "XIVAutorotation"
FIGHT = XIVA / "XIVA/Engine/Helpers/Fight"
STRATS = ROOT / "Alxaal/Strats"
TIMELINES = ROOT / "Alxaal/Timelines"

HEADER = "// Copied from XIVA by Tools/sync_from_xiva.py: change it there.\n"

# Fights with marks: territory -> timeline folder.
FIGHTS = {
    1363: "Dawntrail/Ultimate/DancingMadUltimate",
    1238: "Dawntrail/Ultimate/FuturesRewrittenUltimate",
    1122: "Endwalker/Ultimate/TheOmegaProtocolUltimate",
    968: "Endwalker/Ultimate/DragonsongsRepriseUltimate",
    887: "Shadowbringers/Ultimate/TheEpicOfAlexanderUltimate",
    777: "Stormblood/Ultimate/TheWeaponsRefrainUltimate",
    733: "Stormblood/Ultimate/TheUnendingCoilOfBahamutUltimate",
}

# What moves the clock. FakeDeath: a scripted death, which the clock goes on through.
WATCHES = {"CombatStart", "CastStart", "Ability", "Targetable", "Untargetable", "Gone", "FakeDeath"}

NAMES = [
    ("XIVA.Engine.Helpers", "Alxaal.Strats"),
    ("XIVA.Integrations", "Alxaal.Strats"),
    ("XIVA.Updaters", "Alxaal.Engine"),
    ("XIVA.UI", "Alxaal.UI"),
    ("TimelineUpdater.CurrentPhaseTime", "FightClock.Time"),
    ("TimelineUpdater.", "FightClock."),
    ("MarkingHelper.GetMarker((HeadMarker)i)", "FightClock.Sign(i)"),
    ("XIVA", "Alxaal"),
]


def read(path):
    return path.read_text(encoding="utf-8-sig").replace("\r\n", "\n")


def write(path, text):
    for old, new in NAMES:
        text = text.replace(old, new)
    path.write_text(HEADER + text, encoding="utf-8", newline="\n")


def once(text, old, new):
    if text.count(old) != 1:
        sys.exit(f"Expected this once in XIVA's file, found it {text.count(old)} times: {old}")
    return text.replace(old, new)


def way():
    """Only the way to a mark, for the dashed line. The auto-walk stays in XIVA."""
    text = read(FIGHT / "StratWalk.cs")
    start = text.index("\t// The way to a mark:")
    touch = re.search(r"\t// This close to a thing on the floor touches it\.\n\tprivate const float Touch = [^\n]+\n", text)
    if not touch:
        sys.exit("StratWalk.cs: Touch isn't where it was.")
    return ("namespace XIVA.Engine.Helpers;\n\n/// <summary>The way from you to a mark, around what lies on the floor.</summary>\n"
            "internal static class StratWalk\n{\n" + touch[0] + "\n" + text[start:])


def stay():
    """How long a melee can stay at the boss before going to a mark: StratWalk's numbers and rule, with only what the countdown needs of the boss."""
    text = read(FIGHT / "StratWalk.cs")
    parts = []
    for pattern in (r"\tprivate const float Pace = [^\n]+\n", r"\tprivate const float Early = [^\n]+\n", r"\tprivate const float HintSpare = [^\n]+\n",
                    r"\tpublic static float StaysFor\(.*?;\n"):
        found = re.search(pattern, text, re.S)
        if not found:
            sys.exit(f"StratWalk.cs: not where it was: {pattern}")
        parts.append(found[0])
    return ("namespace XIVA.Engine.Helpers;\n\n"
            "// The boss a melee hits. Reach: how far from its middle a GCD still lands. AtBoss: real melee are in reach now (StratMelee).\n"
            "internal readonly record struct WalkHits(Vector2 Boss, float Reach, bool AtBoss)\n{\n"
            "\tpublic bool Lands(Vector2 from) => Vector2.Distance(from, Boss) <= Reach;\n}\n\n"
            "internal static class StratStay\n{\n" + "".join(parts[:3]) + "\n" + parts[3] + "}\n")


def melee():
    """The countdown's half of StratMelee: when real melee are at the boss, and the measured time per step."""
    text = read(FIGHT / "StratMelee.cs")
    text, n = re.subn(r"\t// As StratRoom, but for a melee staying at the boss:.*?\n\t\};\n\n", "", text, flags=re.S)
    text, m = re.subn(r"\tpublic static float RoomOf\(StratLive live\)[^\n]+\n\n", "", text)
    room = re.search(r"\tpublic static string Id\(StratLive live\)[^\n]+\n", read(FIGHT / "StratRoom.cs"))
    if n != 1 or m != 1 or not room:
        sys.exit("StratMelee.cs or StratRoom.cs: no longer looks as expected.")
    text = once(text, "StratRoom.Id(live)", "Id(live)")
    return once(text, "\tpublic static float HintOf(", room[0].replace("public", "private") + "\n\tpublic static float HintOf(")


def asumech():
    """Only what the marks read from AsuMech: its enemies' looks, and its strat and role for the warning."""
    text = read(XIVA / "XIVA/Integrations/AsuMechLink.cs")
    every = re.search(r"\tprivate const long LookUpEvery = [^\n]+\n", text)
    if not every:
        sys.exit("AsuMechLink.cs: LookUpEvery isn't where it was.")
    text = once(text, "\t// Lets go of AsuMech, so that it can be unloaded.\n\tpublic static void Forget() => (_setMoving, _lookedUpAt) = (null, 0);\n\n", "")
    text = once(text, "\t// The same for its enemies, once the marks stop.\n", "\t// Lets go of AsuMech once the marks stop, so that it can be unloaded.\n")
    return ("using ECommons.Logging;\nusing ECommons.Reflection;\n\nnamespace XIVA.Integrations;\n\n// Reads AsuMech's practice runs. Changes nothing there.\n"
            "internal static class AsuMechLink\n{\n\t// AsuMech may be reloaded at any time: its object is looked up again this often.\n" + every[0] + "\n"
            + text[text.index("\tprivate static object? _game;"):])


def check_idle_steps(files):
    """Engine/IdleSteps.cs names preview steps by their words: they have to be in XIVA still."""
    names = re.findall(r'^\t\t"(.+)",$', read(ROOT / "Alxaal/Engine/IdleSteps.cs"), re.M)
    if not names:
        sys.exit("IdleSteps.cs: no names found.")
    everything = "".join(text for name, text in files.items() if ".Scenes." in name)
    for name in names:
        if name not in everything:
            sys.exit(f"IdleSteps.cs: no step in XIVA has these words any more: {name}")


def timeline(territory, folder):
    rows = ["Phase,Name,Watch,OID,Arg,Time"]
    for line in read(XIVA / "XIVA.Timeline" / folder / "timeline.csv").split("\n"):
        c = line.split(",")
        if not line.startswith("#") and len(c) >= 8 and c[2] in WATCHES:
            rows.append(",".join([c[0], c[1], c[2], c[4], c[5], c[7]]))
    if len(rows) < 10:
        sys.exit(f"{folder}: only {len(rows) - 1} rows that move the clock.")
    (TIMELINES / f"{territory}.csv").write_text("\n".join(rows) + "\n", encoding="utf-8", newline="\n")
    return len(rows) - 1


def main():
    if not FIGHT.is_dir():
        sys.exit(f"No XIVA in {XIVA}")

    files = {p.name: read(p) for p in sorted(FIGHT.glob("*Strats*.cs"))}
    for name in ("StratLive.cs", "StratScene.cs", "StratPicks.cs", "StratRoles.cs", "StratReader.cs", "StratPath.cs", "PracticeStrat.cs"):
        files[name] = read(FIGHT / name)
    files["StratWay.cs"] = way()
    files["StratStay.cs"] = stay()
    files["StratMelee.cs"] = melee()
    files["AsuMechLink.cs"] = asumech()
    files["PluginReflection.cs"] = read(XIVA / "XIVA/Integrations/PluginReflection.cs")
    for name in ("StratCueArt.cs", "StratCueTextures.cs"):
        files[name] = read(XIVA / "XIVA/UI/Overlays" / name)
    for name in ("PracticeClock.cs", "PracticeRows.cs"):
        files[name] = read(XIVA / "XIVA/Updaters" / name)

    # Words about Splatoon, which isn't shown here.
    files["TeaStrats.Scenes.P2.cs"] = once(files["TeaStrats.Scenes.P2.cs"], " Splatoon keeps its letter under them until the end", "")

    for territory in FIGHTS:
        if not any(f"Territory = {territory};" in text for text in files.values()):
            sys.exit(f"No strats for territory {territory} in XIVA.")

    check_idle_steps(files)
    STRATS.mkdir(exist_ok=True)
    TIMELINES.mkdir(exist_ok=True)
    for old in [*STRATS.glob("*.cs"), *TIMELINES.glob("*.csv")]:
        old.unlink()
    for name, text in files.items():
        write(STRATS / name, text)
    for territory, folder in FIGHTS.items():
        print(f"{folder.split('/')[-1]}: {timeline(territory, folder)} rows")
    print(f"{len(files)} files from {XIVA.name}")


main()
