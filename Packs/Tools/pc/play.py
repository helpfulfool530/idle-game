#!/usr/bin/env python3
"""Plays the Linux or Windows program from a list of steps on a screen of its own, which no one sees, and saves pictures of it.

    play.py PROGRAM "STEPS" PICTURES [-s 1920x1080] [-o HOME] [-- arguments for the game]

Needs Xvfb, openbox, xdotool and Python's Pillow, and wine for an .exe. HOME is a folder that stands in for the player's own, so that real
books are never touched; give the same one again to go on with its books. Steps are parted by ";" and places are in page units (1600 by 900,
or 720 across on an upright page):
    click X,Y | drag X,Y X,Y | key Escape | wait S | shot NAME | size WxH (of the window) | away | back | kill | quit | start | save PLACE FILE | files | alive
"""
import os, shutil, signal, subprocess, sys, time
from PIL import ImageGrab

args = sys.argv[1:]
game_args = args[args.index("--") + 1:] if "--" in args else []
args = args[:args.index("--")] if "--" in args else args
def option(name, otherwise):
    if name not in args: return otherwise
    i = args.index(name); v = args[i + 1]; del args[i:i + 2]; return v
screen, home = option("-s", "1920x1080"), os.path.abspath(option("-o", "/tmp/play-home"))
program, steps, out = os.path.abspath(args[0]), args[1], args[2]
os.makedirs(out, exist_ok=True); os.makedirs(home, exist_ok=True)
wine = program.endswith(".exe")
number = next(n for n in range(90, 200) if not os.path.exists(f"/tmp/.X{n}-lock"))
kept = {k: v for k, v in os.environ.items() if k in ("PATH", "USER", "LANG")}  # wine falls over some of the rest
env = dict(kept, DISPLAY=f":{number}", HOME=home, XDG_CONFIG_HOME=home + "/.config", WINEDEBUG="-all", WINEPREFIX=home + "/wine", LIBGL_ALWAYS_SOFTWARE="1")
quiet = dict(env=env, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
folder = (home + "/wine/drive_c/users/" + os.environ.get("USER", "root") + "/AppData/LocalLow" if wine else home + "/.config/unity3d") + "/Knobcone Studios/Liber Seminum"
# No one hears it, but the game must find something to play its sounds on.
open(home + "/.asoundrc", "w").write("pcm.!default { type null }\nctl.!default { type null }\n")
books = folder + ("/Books for testing" if "-try" in game_args else "/Books")
screen_server = subprocess.Popen(["Xvfb", env["DISPLAY"], "-screen", "0", screen + "x24"], **quiet); time.sleep(1)
manager = subprocess.Popen(["openbox"], **quiet)
game = None

def x(*a): return subprocess.run(["xdotool", *map(str, a)], env=env, capture_output=True, text=True).stdout.strip()
def window():
    found = x("search", "--onlyvisible", "--name", "^Liber Seminum$").split()
    return found[-1] if found else None
def start():
    global game
    log = home + "/player.log"
    began = time.time()
    game = subprocess.Popen((["wine"] if wine else []) + [program, "-logFile", ("Z:" if wine else "") + log] + game_args, start_new_session=True, **quiet)
    while not window():
        if time.time() - began > 90 or game.poll() is not None: sys.exit("the game did not open; see " + log)
        time.sleep(0.3)
    x("windowactivate", "--sync", window()); time.sleep(5)
    print("opened after %.1f s, window %s" % (time.time() - began, shape()))
def shape():
    g = dict(l.split("=") for l in x("getwindowgeometry", "--shell", window()).splitlines())
    return int(g["X"]), int(g["Y"]), int(g["WIDTH"]), int(g["HEIGHT"])
def place(p):
    px, py = map(float, p.split(","))
    wx, wy, w, h = shape()
    if w < h * 0.9: pw, ph = 720, max(1060, min(1640, round(720 * h / w)))
    else: pw, ph = 1600, 900
    k = min(w / pw, h / ph)
    return round(wx + w / 2 + (px - pw / 2) * k), round(wy + h / 2 + (py - ph / 2) * k)
def stop(sig):
    try: os.killpg(game.pid, sig)
    except ProcessLookupError: pass
    game.wait(20)

try:
    start()
    for step in filter(None, (s.strip() for s in steps.split(";"))):
        what, *a = step.split()
        if what == "click":
            x("mousemove", *place(a[0])); time.sleep(0.15); x("mousedown", 1); time.sleep(0.12); x("mouseup", 1); time.sleep(0.5)
        elif what == "drag":
            p, q = place(a[0]), place(a[1]); x("mousemove", *p); time.sleep(0.15); x("mousedown", 1)
            for i in range(1, 9): x("mousemove", *(round(p[n] + (q[n] - p[n]) * i / 8) for n in (0, 1))); time.sleep(0.05)
            x("mouseup", 1); time.sleep(0.3)
        elif what == "key": x("key", *a); time.sleep(0.6)
        elif what == "wait": time.sleep(float(a[0]))
        elif what == "shot": ImageGrab.grab(xdisplay=env["DISPLAY"]).save(f"{out}/{a[0]}.png")
        elif what == "size": x("windowsize", "--sync", window(), *a[0].split("x")); time.sleep(1.5)
        elif what == "away": other = subprocess.Popen(["xmessage", "-geometry", "+5+5", "another program"], **quiet); time.sleep(1); x("windowactivate", "--sync", x("search", "--name", "xmessage").split()[-1]); time.sleep(0.5)
        elif what == "back": other.kill(); time.sleep(0.3); x("windowactivate", "--sync", window()); time.sleep(0.8)
        elif what == "kill": stop(signal.SIGKILL); print("killed")
        elif what == "quit": x("key", "alt+F4"); game.wait(20); print("closed by its window, code", game.returncode)
        elif what == "start": start()
        elif what == "save": os.makedirs(books, exist_ok=True); shutil.copy(a[1], f"{books}/book{a[0]}.json")
        elif what == "alive":
            for _ in range(20):
                if game.poll() is not None: break
                time.sleep(0.25)
            print("running" if game.poll() is None else f"ended, code {game.returncode}")
        elif what == "files": print("\n".join(f"{f} {os.path.getsize(books + '/' + f)}" for f in sorted(os.listdir(books))) if os.path.isdir(books) else "no books")
        elif what == "window": print("window", shape())
        else: sys.exit("no such step: " + step)
    lines = open(home + "/player.log", errors="replace").read().splitlines()
    bad = sorted({l[:200] for l in lines if any(w in l for w in ("Exception", "Error", "error:", "Could not", "did not come", "No picture"))})
    print("\n".join(bad[:12]) or "clean log")
finally:
    if game and game.poll() is None: stop(signal.SIGKILL)
    manager.kill(); screen_server.kill()
