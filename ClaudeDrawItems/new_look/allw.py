"""every clip through newdog -> out/<clip>.npy ; python3 allw.py part parts [clips]"""
import sys,os,json,time,traceback
import newdog as W, numpy as np
import pet as P, pet2 as Q, sleep as S
W.GR.update(pet_start=P.start_frames,pet_loop=P.loop_frames,pet_end=P.end_frames,pet_cursor_start=P.cursor_start,pet_cursor_loop=P.cursor_loop,pet_cursor_end=P.cursor_end,pat_start=Q.pat_start,pat_loop=Q.pat_loop,pat_end=Q.pat_end,belly_start=Q.belly_start,belly_loop=Q.belly_loop,belly_end=Q.belly_end,doze_off=S.doze_off,sleep_dream=S.sleep_dream,wake_up=S.wake_up,get_up=S.get_up)
J=json.load(open(W.J+'ronda_anim.json'))
if __name__=='__main__':
    os.makedirs('out',exist_ok=True); a,b=map(int,sys.argv[1:3]); ns=sys.argv[3].split(',') if len(sys.argv)>3 else [n for n in J['clips'] if n in W.GR]
    if a==0: print('not covered',[n for n in J['clips'] if n not in W.GR])
    ns=[n for n in ns if n in W.GR and n.startswith(('bone_','bowl_'))==bool(os.environ.get('NOSNACK'))]; ns.sort(key=lambda n:-J['clips'][n]['frames'])
    for n in ns[a::b]:
        try:
            W.LEFT=[]; r=W.clip(n)
            if max(W.LEFT or [0])>6: print(n,'old coat px',max(W.LEFT),'frame',int(np.argmax(W.LEFT)),flush=True)
            if len(r)!=J['clips'][n]['frames']: print(n,'frames',len(r),J['clips'][n]['frames'])
            np.save(f'out/{n}.npy',r)
        except Exception as e: print(n,'ERR',repr(e)[:150],traceback.extract_tb(e.__traceback__)[-1])
