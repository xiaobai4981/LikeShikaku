"""Serve a locally built Unity WebGL review with correct compression and MIME headers."""
from http.server import ThreadingHTTPServer, SimpleHTTPRequestHandler
from pathlib import Path
import argparse, os

class Handler(SimpleHTTPRequestHandler):
    def guess_type(self, path):
        clean = path[:-3] if path.endswith('.br') else path[:-3] if path.endswith('.gz') else path
        if clean.endswith('.wasm'): return 'application/wasm'
        if clean.endswith('.js'): return 'application/javascript'
        if clean.endswith('.data'): return 'application/octet-stream'
        return super().guess_type(clean)
    def end_headers(self):
        if self.path.split('?')[0].endswith('.br'): self.send_header('Content-Encoding', 'br')
        if self.path.split('?')[0].endswith('.gz'): self.send_header('Content-Encoding', 'gzip')
        self.send_header('Cache-Control', 'no-cache')
        self.send_header('Cross-Origin-Opener-Policy', 'same-origin')
        self.send_header('Cross-Origin-Embedder-Policy', 'require-corp')
        super().end_headers()

if __name__ == '__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--port',type=int,default=8765)
    parser.add_argument('--directory',default=str(Path(__file__).resolve().parents[2]/'Builds/LocalReview/WebGL'))
    args=parser.parse_args()
    target=Path(args.directory).resolve()
    if not (target/'index.html').is_file(): raise SystemExit('Build the WebGL review first: no index.html in '+str(target))
    os.chdir(target)
    print('Local review: http://127.0.0.1:'+str(args.port),flush=True)
    ThreadingHTTPServer(('127.0.0.1',args.port),Handler).serve_forever()
