"""Uses trip? like a person: starts it, looks at the screen, finds the white knob in the picture, clicks it there,
and expects the visual to close. eye.py <name> <seconds to watch> <command...>"""
import subprocess
import sys
import time

from PIL import Image

name, watch, command = sys.argv[1], float(sys.argv[2]), sys.argv[3:]
is_mac = sys.platform == "darwin"


def picture(path):
    subprocess.run(["screencapture", "-x", path] if is_mac else ["import", "-window", "root", path], check=True)
    return Image.open(path).convert("RGB")


def screen_width():
    if not is_mac:
        return None
    script = "ObjC.import('Cocoa'); $.NSScreen.mainScreen.frame.size.width"
    return float(subprocess.check_output(["osascript", "-l", "JavaScript", "-e", script]))


def knob(image, ratio):
    pixels, (width, height) = image.load(), image.size
    reach, best = 5 * ratio, (0, 0, 0)
    spots = [(int(a * reach / 2), int(b * reach / 2)) for a in range(-2, 3) for b in range(-2, 3) if a * a + b * b < 6]
    for y in range(int(40 * ratio), height - int(12 * ratio), 2):
        for x in range(12, width - 12, 2):
            if min(pixels[x, y]) < 225:
                continue
            count = sum(min(pixels[x + a, y + b]) > 225 for a, b in spots)
            # the switch around it is violet, which no page or document is
            beside = [pixels[max(0, int(x - far * ratio)), int(y + up * ratio)] for far in (12, 14) for up in (-3, 0, 3)]
            if count > best[0] and all(b > r + 40 and b > g + 40 for r, g, b in beside):
                best = (count, x, y)
    return best


def click(x, y):
    if is_mac:
        script = """ObjC.import('Cocoa'); const p = $.CGPointMake(%f, %f)
        for (const type of [5, 5, 1, 2]) { $.CGEventPost(0, $.CGEventCreateMouseEvent($(), type, p, 0)); delay(0.25) }""" % (x, y)
        subprocess.run(["osascript", "-l", "JavaScript", "-e", script], check=True)
    else:
        for step in (["mousemove", str(int(x) - 3), str(int(y))], ["mousemove", str(int(x)), str(int(y))], ["click", "1"]):
            subprocess.run(["xdotool", *step], check=True)
            time.sleep(0.4)


started = time.time()
trip = subprocess.Popen(command)
time.sleep(watch)
if trip.poll() is not None:
    sys.exit("It ended by itself after %.0f s, code %s" % (time.time() - started, trip.returncode))
for attempt in range(6):
    image = picture("%s-%d.png" % (name, attempt))
    ratio = image.width / screen_width() if is_mac else 1
    count, x, y = knob(image, ratio)
    print("picture", image.size, "ratio", ratio, "knob", count, "at", x, y, flush=True)
    if count > 12:
        click(x / ratio, y / ratio)
        try:
            trip.wait(20)
        except subprocess.TimeoutExpired:
            print("still open", flush=True)
            continue
        picture(name + "-after.png")
        print("closed by click", attempt + 1, "with code", trip.returncode)
        sys.exit(trip.returncode)
    time.sleep(1)
trip.kill()
sys.exit("Never closed")
