"""Maneja ContaBee en un celular Android conectado por USB. Guía: docs/guias/manejar-el-celular.md

Uso: python scripts/celular/cel.py accion [accion ...]
  ver              lista lo que hay en pantalla (* = se puede tocar)
  toca:TEXTO       toca lo que diga ese texto
  xy:X,Y           revisa lo que hay debajo y toca ahí
  revisa:X,Y       solo revisa si ese toque está permitido
  desliza:X1,Y1,X2,Y2 | atras | escribe:TEXTO | espera:SEGUNDOS
  foto:NOMBRE      guarda la pantalla en la carpeta temporal contabee-fotos
  prueba           revisa el filtro de textos prohibidos, sin celular

Antes de cada paso confirma que ContaBee está al frente. Se niega a tocar lo que envía, compra, crea o borra."""
import os, re, shutil, subprocess, sys, tempfile, time

ADB=shutil.which("adb") or r"C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe"
sys.stdout.reconfigure(encoding='utf-8')  # la consola de Windows no puede imprimir los íconos
# Fuera del repositorio: las fotos muestran datos reales y el repositorio es público.
FOTOS=os.path.join(tempfile.gettempdir(),'contabee-fotos')
PROHIBIDO=re.compile(r'^(enviar|compartir contabee|invitar por|comprar|crear|registrar|guardar|agregar|actualizar|eliminar|cerrar sesi|canjear|aplicar|vincular$|confirmar|sí|si$|aceptar|mi equipo|contabee$|enviar invit|desactivar|restaurar)',re.I)
def adb(*a,t=20): return subprocess.run([ADB,*a],capture_output=True,timeout=t).stdout
def frente():
    o=adb('shell','dumpsys activity activities').decode('utf-8','replace')
    m=re.search(r'(topResumedActivity|mResumedActivity).*',o)
    if not m or 'contabee' not in m.group(0).lower(): sys.exit('ALTO: ContaBee no esta al frente')
def nodos():
    for _ in range(3):
        x=adb('exec-out','uiautomator','dump','/dev/tty').decode('utf-8','replace')
        r=[]
        for n in re.findall(r'<node [^>]*>',x):
            g=lambda k:(re.search(k+r'="([^"]*)"',n) or [0,''])[1]
            if 'contabee' not in g('package').lower(): continue
            b=list(map(int,re.findall(r'\d+',g('bounds'))))
            t=g('text') or g('content-desc')
            if len(b)==4 and (t or g('clickable')=='true'): r.append((t,b,g('clickable')=='true',g('enabled')=='true',g('class').split('.')[-1]))
        if r: return r
        time.sleep(1)
    return []
def prohibido(ns,x,y):
    """Texto prohibido que se tocaría en x,y, o None. Mira también dentro del botón que recibe el toque."""
    dentro=lambda b:b[0]<=x<=b[2] and b[1]<=y<=b[3]
    cs=[n for n in ns if n[2] and dentro(n[1])]
    c=min(cs,key=lambda n:(n[1][2]-n[1][0])*(n[1][3]-n[1][1]))[1] if cs else None
    for n in ns:
        b=n[1]; hijo=c and b[0]>=c[0] and b[1]>=c[1] and b[2]<=c[2] and b[3]<=c[3]
        if n[0] and (dentro(b) or hijo) and PROHIBIDO.match(n[0].strip()): return n[0]
def revisa(v):
    x,y=map(int,v.split(','))
    if (x,y)==(49,126): return  # flecha o menú de arriba, en pantalla de 720x1612
    ns=nodos()
    if not ns: sys.exit('ALTO: no pude leer la pantalla antes de tocar '+v)
    t=prohibido(ns,x,y)
    if t: sys.exit('ALTO: debajo de '+v+' esta: '+t)
def prueba():
    ns=[('',[0,0,100,50],True,True,'Button'),('Cerrar sesión',[60,10,90,40],False,True,'TextView'),('Ver detalles',[0,60,100,90],True,True,'Button')]
    assert prohibido(ns,10,10)=='Cerrar sesión'  # el texto está dentro del botón, aunque no bajo el dedo
    assert prohibido(ns,10,70) is None and prohibido(ns,10,200) is None
    assert all(PROHIBIDO.match(t) for t in ('Enviar','Comprar ahora','Eliminar cuenta','Guardar','Sí'))
    assert not any(PROHIBIDO.match(t) for t in ('Cancelar','Filtros','Inicio'))
    print('filtro bien')
for p in sys.argv[1:]:
    k,_,v=p.partition(':')
    if k=='prueba': prueba(); continue
    if k=='espera': time.sleep(float(v)); continue
    frente()
    if k=='ver':
        for t,b,c,e,cl in nodos(): print(('*' if c else ' '),('' if e else '[apagado] ')+(t or f'({cl})')[:400],b)
    elif k=='foto':
        os.makedirs(FOTOS,exist_ok=True); f=os.path.join(FOTOS,v+'.png')
        with open(f,'wb') as h: h.write(adb('exec-out','screencap','-p'))
        print(f)
    elif k=='toca':
        if PROHIBIDO.match(v): sys.exit('ALTO: accion prohibida: '+v)
        c=[n for n in nodos() if n[0].strip()==v] or [n for n in nodos() if v.lower() in n[0].lower()]
        if not c: sys.exit('No encuentro: '+v)
        if PROHIBIDO.match(c[0][0].strip()): sys.exit('ALTO: accion prohibida: '+c[0][0])
        b=c[0][1]; adb('shell','input','tap',str((b[0]+b[2])//2),str((b[1]+b[3])//2)); time.sleep(1.5)
    elif k=='revisa': revisa(v); print('libre',v)
    elif k=='xy': revisa(v); adb('shell','input','tap',*v.split(',')); time.sleep(1.5)
    elif k=='desliza': adb('shell','input','swipe',*v.split(','),'350'); time.sleep(1.2)
    elif k=='atras':
        if any(n[0].startswith('Abrir panel lateral') for n in nodos()): sys.exit('ALTO: atras aqui sale de la app')
        adb('shell','input','keyevent','4'); time.sleep(1.2)
    elif k=='escribe': adb('shell','input','text',v.replace(' ','%s')); time.sleep(.8)
    else: sys.exit('accion desconocida '+k)
