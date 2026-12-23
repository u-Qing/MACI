"""清除進度圖示（FR-9.14）。先執行 gen9。"""
g8=open('gen8.py').read();exec(g8.split('# ---------- 面板')[0])
def icon(n,b,w=10,d=UI):out(n,128,128,'',f'<g fill="none" stroke="#fff" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round">{b}</g>',d)
icon('ic_trash','<path d="M22 34H106M48 34V20H80V34M34 34L40 108H88L94 34M54 52V90M74 52V90"/>')
