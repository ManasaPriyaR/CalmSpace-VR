"""CalmSpace local console. No network listener beyond loopback."""
import asyncio, json, time, threading, argparse, math
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from secrets import token_hex
now = time.monotonic
sample = (0,0)
state = (0,{})
stop = threading.Event()
source_id = 'CalmSpace-'+token_hex(8)
synthetic = False

def decode(b):
    if len(b)<2 or b[0]&6==4: return 0
    n=1+(b[0]&1)
    if len(b)<1+n: return 0
    x=int.from_bytes(b[1:n+1],'little')
    return x if 0<x<=255 else 0

def receive(data):
    global sample
    sample=now(),data

async def relay(out):
    from bleak import BleakClient, BleakScanner
    def callback(_,raw):
        bpm=decode(raw)
        if bpm: out.push_sample([bpm])
    while True:
        try:
            sensor=await BleakScanner.find_device_by_filter(lambda dev,ad:(ad.local_name or '').startswith('Polar H10'))
            if sensor:
                print('Connecting to',sensor.name)
                async with BleakClient(sensor) as client:
                    await client.start_notify('00002a37-0000-1000-8000-00805f9b34fb',callback)
                    while client.is_connected: await asyncio.sleep(.5)
        except Exception as exc: print(exc)
        await asyncio.sleep(2)

def listen():
    from pylsl import StreamInlet,resolve_byprop,local_clock
    while True:
        try:
            streams=resolve_byprop('source_id',source_id,timeout=3)
            if not streams: continue
            inlet=StreamInlet(streams[0],max_buflen=2)
            while True:
                data,ts=inlet.pull_sample(timeout=5)
                if not data: break
                if abs(local_clock()-ts)<2: receive(int(data[0]))
            inlet.close_stream()
        except Exception as exc:
            print(exc)
            time.sleep(1)

def simulate(out):
    while True:
        bpm=round(73+4*math.sin(now()/3))
        if out: out.push_sample([bpm])
        else: receive(bpm)
        time.sleep(1)

def current():
    stamp,obj=state
    if stop.is_set() or now()-stamp>1.5: return {'running':False}
    return obj

def ingest(obj):
    global state
    if type(obj.get('running')) is not bool: raise ValueError()
    for key,lo,hi in [('scene',0,2),('level',1,4),('hr',0,255),('distress',0,10),('size',1,6),('speed',1,6),('count',1,10),('distance',1,6),('dusk',0,1),('pace',1,20)]:
        if type(obj.get(key)) is not int or not lo<=obj[key]<=hi: raise ValueError()
    if not obj['running']: stop.clear()
    state=now(),obj
    return {'stop':stop.is_set()}

class Handler(BaseHTTPRequestHandler):
    def log_message(self,*args): pass
    def allowed(self):
        return self.headers.get('Host') in ('localhost:8765','127.0.0.1:8765')
    def send(self,obj):
        html=isinstance(obj,bytes)
        body=obj if html else json.dumps(obj).encode()
        self.send_response(200)
        self.send_header('Content-Type','text/html; charset=utf-8' if html else 'application/json')
        self.send_header('Cache-Control','no-store')
        self.send_header('Content-Length',str(len(body)))
        self.end_headers()
        self.wfile.write(body)
    def do_GET(self):
        if not self.allowed(): return self.send_error(403)
        if self.path in ('/','/index.html'):
            page=Path(__file__).with_name('index.html').read_text(encoding='utf-8-sig')
            if synthetic: page=page.replace("reset('LSL')","reset('Synthetic test')").replace('Local LSL','Synthetic test')
            self.send(page.encode())
        elif self.path=='/pulse':
            ts,bpm=sample
            self.send({'bpm':bpm if now()-ts<2 else 0})
        elif self.path=='/state': self.send(current())
        else: self.send_error(404)
    def do_POST(self):
        if not self.allowed(): return self.send_error(403)
        if self.path=='/stop' and self.headers.get('X-CalmSpace')=='controller' and not self.headers.get('Origin'):
            stop.set()
            return self.send({'stop':True})
        if self.path!='/state' or self.headers.get('Origin')!='http://'+self.headers['Host'] or self.headers.get('Content-Type')!='application/json':
            return self.send_error(403)
        try:
            n=int(self.headers['Content-Length'])
            if not 0<n<512: raise ValueError()
            self.send(ingest(json.loads(self.rfile.read(n))))
        except (TypeError,ValueError,AttributeError): self.send_error(400)

def background(fn,*args):
    threading.Thread(target=fn,args=args,daemon=True).start()

if __name__=='__main__':
    p=argparse.ArgumentParser()
    p.add_argument('--mode',choices=['polar','test-lsl','demo'],default='polar')
    mode=p.parse_args().mode
    synthetic=mode!='polar'
    server=ThreadingHTTPServer(('127.0.0.1',8765),Handler)
    out=None
    if mode!='demo':
        from pylsl import StreamInfo,StreamOutlet
        out=StreamOutlet(StreamInfo('CalmSpaceTest' if synthetic else 'CalmSpaceH10','HeartRate',1,0,'int32',source_id))
        background(listen)
    if synthetic: background(simulate,out)
    else:
        import bleak
        background(asyncio.run,relay(out))
    print(mode,'Open http://127.0.0.1:8765 in one browser tab')
    server.serve_forever()
