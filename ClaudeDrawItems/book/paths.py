"""Where everything is. WORK: a scratch folder outside the repo (RONDA_BOOK_WORK), nothing in it has to be kept"""
import os,sys,tempfile
HERE=os.path.dirname(os.path.abspath(__file__)); REPO=os.path.abspath(HERE+'/../..'); ASSETS=REPO+'/src/App/Assets/'; WORK=os.environ.get('RONDA_BOOK_WORK') or os.path.join(tempfile.gettempdir(),'ronda_book')
for d in('outw','site/project','snd/rec'): os.makedirs(os.path.join(WORK,d),exist_ok=True)
os.makedirs(ASSETS+'Book',exist_ok=True); os.environ.setdefault('MARKS','1'); sys.path[:0]=[HERE,REPO+'/ClaudeDrawItems']; os.chdir(WORK)
