import functools
import http.server
import os
import socketserver
import threading
import webbrowser

ROOT = os.path.dirname(os.path.abspath(__file__))

class ReusableServer(socketserver.TCPServer):
    allow_reuse_address = True

def main():
    handler = functools.partial(http.server.SimpleHTTPRequestHandler, directory=ROOT)
    server = None
    port = 8000
    for p in range(8000, 8010):
        try:
            server = ReusableServer(("127.0.0.1", p), handler)
            port = p
            break
        except OSError:
            continue
    if server is None:
        print("Bos port bulunamadi (8000-8009).")
        return
    url = f"http://127.0.0.1:{port}"
    print(f"FETIH hazir: {url}")
    print("Oyunu kapatmak icin bu pencereyi kapatabilirsiniz.")
    threading.Timer(0.5, lambda: webbrowser.open(url)).start()
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        pass
    finally:
        server.server_close()

if __name__ == "__main__":
    main()
