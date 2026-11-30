"""
Servidor local para testar o build WebGL (PC e celular na mesma rede Wi-Fi).
Manda o navegador NÃO guardar cache, para nunca misturar arquivos de builds diferentes.

Uso (na pasta do projeto):
    python Tools/serve_webgl.py
Depois abra http://localhost:8080 (ou http://IP-do-PC:8080 no celular).
"""
import functools
import http.server
import os

PORT = 8080
FOLDER = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Builds", "WebGL")


class NoCacheHandler(http.server.SimpleHTTPRequestHandler):
    def end_headers(self):
        self.send_header("Cache-Control", "no-store, must-revalidate")
        self.send_header("Expires", "0")
        super().end_headers()


if __name__ == "__main__":
    handler = functools.partial(NoCacheHandler, directory=os.path.abspath(FOLDER))
    with http.server.ThreadingHTTPServer(("0.0.0.0", PORT), handler) as server:
        print("Servindo", os.path.abspath(FOLDER), "em http://localhost:%d" % PORT)
        server.serve_forever()
