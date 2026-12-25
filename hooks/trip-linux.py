"""trip? on Linux: shows trip.html full screen in a browser, and waits until it is closed.

No desktop lets one app cover another's window everywhere, so here the visual takes the whole screen.
The page is served to this computer alone, because browsers installed as snaps can't open files in hidden folders.
"""
import http.server
import shutil
import subprocess
import sys
import tempfile
import webbrowser

BROWSERS = ["google-chrome", "google-chrome-stable", "chromium", "chromium-browser", "brave-browser", "microsoft-edge"]

with open(sys.argv[1], "rb") as file:
    page = file.read()
state = {"is_open": True, "trouble": ""}


class Handler(http.server.BaseHTTPRequestHandler):
    timeout = 1  # browsers open spare connections that say nothing, and those must not hold up a click

    def answer(self, code, body=b""):
        self.send_response(code)
        self.send_header("Content-Type", "text/html; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def do_GET(self):
        self.answer(*((200, page) if self.path == "/" else (404,)))

    def do_POST(self):
        said = self.rfile.read(min(int(self.headers.get("Content-Length", 0)), 4000)).decode("utf-8", "replace")
        self.answer(204)
        if self.path in ("/closed", "/failed"):
            state["is_open"] = False
            state["trouble"] = said if self.path == "/failed" else ""

    def log_message(self, *args):
        pass


class Server(http.server.HTTPServer):
    timeout = 90  # the page speaks up every 30 seconds, so by then it is gone

    def handle_timeout(self):
        state["is_open"] = False


server = Server(("127.0.0.1", 0), Handler)
url = "http://127.0.0.1:%d/" % server.server_port
browser = next(filter(None, map(shutil.which, BROWSERS)), None)
profile = tempfile.mkdtemp(prefix="trip-")
process = None
if browser:
    flags = ["--start-fullscreen", "--no-first-run", "--no-default-browser-check", "--user-data-dir=" + profile]
    process = subprocess.Popen([browser, "--app=" + url, *flags], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
elif not webbrowser.open(url):
    sys.exit("No web browser was found")
while state["is_open"]:
    server.handle_request()
if process:
    process.terminate()
    process.wait()
shutil.rmtree(profile, ignore_errors=True)
sys.exit(state["trouble"] or 0)
