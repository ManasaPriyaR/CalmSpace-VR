import bridge as b
import io,json
from types import SimpleNamespace
from pathlib import Path
for data,val in [([0,75],75),([1,110,0],110),([4,80],0),([1,0],0),([],0)]:
    assert b.decode(bytes(data))==val
s=dict(scene=2,level=2,hr=78,distress=3,size=3,speed=2,count=4,distance=3,dusk=0,pace=5,running=True)
def request(method,path,obj=None):
    data=json.dumps(obj).encode()
    headers={'Host':'127.0.0.1:8765','Content-Length':str(len(data)),'Content-Type':'application/json'}
    if path=='/stop':headers['X-CalmSpace']='controller'
    else: headers['Origin']='http://127.0.0.1:8765'
    resp=[]
    x=SimpleNamespace(path=path,headers=headers,rfile=io.BytesIO(data),send=resp.append,send_error=resp.append,allowed=lambda:True)
    method(x)
    return resp[0]
get=b.Handler.do_GET
post=b.Handler.do_POST
assert b'CalmSpace' in request(get,'/')
assert not request(post,'/state',s)['stop']
assert request(get,'/state')==s
assert request(post,'/stop')['stop']
assert request(post,'/state',s)['stop']
assert not request(get,'/state')['running']
assert not request(post,'/state',dict(s,running=False))['stop']
request(post,'/state',s)
b.state=(b.now()-2,s)
assert not request(get,'/state')['running']
assert request(post,'/state',dict(s,level=8))==400
b.receive(86)
assert request(get,'/pulse')['bpm']==86
b.sample=(b.now()-3,86)
assert request(get,'/pulse')['bpm']==0
print('PASS: BLE flags, direct handler tests, stale console, emergency stop, stale pulse')
