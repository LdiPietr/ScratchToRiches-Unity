
#!/usr/bin/env python3
"""Comparative model, not Unity or a human duration measurement."""
import re, json, statistics as stats, math, random, csv, argparse
from collections import Counter
from functools import lru_cache
from project_source import ROOT,load_skills,read_script
skills={x['id']:x for x in sorted(load_skills(),key=lambda x:x['sortOrder']) if x['demoEligible']}
REQ={k:[(i,int(n)) for i,n in (s.split(':') for s in v['prerequisites'].split(';') if s)] for k,v in skills.items()}
EFFECTS={k:[(int(s),int(o),float(v)) for s,o,v in re.findall(r'- stat: (\d+)\s+operation: (\d+)\s+value: ([-.\d]+)',(ROOT/'Assets'/'Resources'/'Skills'/f'{k}.asset').read_text())] for k in skills}
keys=list(skills); keyidx={k:i for i,k in enumerate(keys)}
base={k:[math.ceil(x['initialPrice']*1.5**l) for l in range(x['maxLevel'])] for k,x in skills.items()}
# V3. Shape based on gear roles and observed net coins per tier, not universal inflation.
candidate={'G01':[15,22,53,112,220],'G02':[33,78],'G03':[68,165],'G04':[158],'G05':[102,220],
'G06':[120,255],'G07':[250],'G08':[700],'C01':[25],'C02':[75],'C03':[240],'C04':[145],'C05':[1600],'C06':[570],'C11':[72,170],
'E01':[18,27,76,156,325],'E02':[54,384,1152],'E03':[145,512,1536],'E04':[238,610],'E05':[58,150],'E06':[218],
'F01':[132],'F02':[380],'F03':[590],'F04':[760]}
assert set(base)==set(candidate) and sum(map(len,base.values()))==44
assert all(len(base[k])==len(candidate[k]) and all(a!=b for a,b in zip(base[k],candidate[k])) for k in keys)
assert all(a<b for vs in candidate.values() for a,b in zip(vs,vs[1:]))
rawplan=re.search(r'FullDemoPlan\s*=\s*\{(.*?)\};',read_script('ScratchAutoplayWindow.cs'),re.S)[1]
plan=[k[0]+k[1:].zfill(2) for k in re.findall(r'SkillId\.([GCEF]\d+)',rawplan)]
planned=Counter(plan); assert len(plan)==28 and set(plan)==set(keys)
@lru_cache(maxsize=30000)
def effects(levels):
    s=[0.0]*31;s[27]=1.0
    for i,k in enumerate(keys):
      if not levels[i]: continue
      for stat,op,v in EFFECTS[k]:
        s[stat]=(s[stat]+v*levels[i] if op==0 else s[stat]*v**levels[i] if op==1 else max(s[stat],v) if op==2 else v)
    return s
@lru_cache(maxsize=300000)
def rolls(seed,tier,t):
    g=random.Random((seed*1000003) ^ (tier*32452843) ^ (t*49999))
    return g.randrange(7),[g.random() for _ in range((tier+3)**2)],g.random(),g.randrange((tier+3)**2),g.sample(range((tier+3)**2),(tier+3)**2)
def settle(seed,tier,t,state,guarantee,streak):
    integer=round
    fav,uniforms,jpr,jix,order=rolls(seed,tier,t);weight=state[27]
    grid=[]
    for u in uniforms:
      r=u*(6+weight)
      grid.append(min(6, int(r) if r<fav else fav if r<fav+weight else int(r-weight+1)))
    jolly=state[28]>0 and (guarantee or jpr<state[29])
    if jolly:grid[jix]=7
    previews=[i for i in order if not jolly or i!=jix][:integer(state[14])+integer(state[18]>0)]
    if jolly and guarantee: previews.insert(0,jix)
    known=set(previews); revealed=[]; remaining=list(order)
    for n in range(min(5,3+integer(state[19]))):
      hits=Counter(revealed); candidates=[i for i in previews if i in remaining]
      if candidates:
        ix=max(candidates,key=lambda i:(grid[i]==7,hits[grid[i]],sum(grid[x]==grid[i] for x in candidates)))
        if grid[ix]!=7 and revealed and not hits[grid[ix]] and not any(grid[x]==grid[ix] for x in candidates if x!=ix):
          ix=next((x for x in remaining if x not in known),ix)
      else:ix=remaining[0]
      revealed.append(grid[ix]); remaining.remove(ix)
    j= revealed.count(7); matches=max(Counter(v for v in revealed if v!=7).values(), default=0)+j
    fee=(0,10,25)[tier]
    if matches<2:return int(state[24])+math.ceil(fee*state[25]),0,j,0
    bonus=1+state[min(23,19+matches)]
    paid=math.ceil(((10,50,110)[tier]+int(state[20]))*matches*bonus)
    return (math.ceil(paid*(1+state[26]*min(4,streak))) if streak and state[26]>0 else paid),min(4,streak+1),j,matches
def run(seed,profile,prices):
    wallet=streak=jolly_left=0; counts=[0,0,0]; lv={k:0 for k in keys}; earned=0; final=None
    end_count=end_gold=0; j_activated=False; first=[None,None,None]; events=[]; bursts=bulk_cash=0; pidx=0; avail={}; outcomes=Counter(); gross_outcomes=Counter()
    def chapter():
        return 5 if counts[2]>=5 else 4 if counts[1]>=9 else 3 if counts[1]>=2 else 2 if counts[0]>=3 else 1
    def legal(k):
        s=skills[k]
        return lv[k]<s['maxLevel'] and chapter()>=s['chapter'] and all(lv[a]>=b for a,b in REQ[k]) and (lv[k]>0 or (counts[1]>=s['requiredFortunato'] and counts[2]>=s['requiredGold']))
    def buy(k):
        nonlocal wallet,jolly_left
        price=prices[k][lv[k]]
        pre=wallet;wallet-=price;lv[k]+=1
        if k=='F04':jolly_left=8
        events.append((sum(counts),k,lv[k],price,pre))
        assert wallet>=0
    def goal(k):
        return 3 if k in ('C03','C05','G08','F04') else 2 if lv[k]<planned[k] else 0
    for t in range(251):
        if profile=='script':
          b=0
          while pidx<len(plan):
            k=plan[pidx]
            if not legal(k) or wallet<prices[k][lv[k]]:break
            buy(k);pidx+=1;b+=1
        else:
          b=0; reserve=(25 if lv['C05'] else 10 if lv['C03'] else 0)
          for _ in range(44):
            available=[k for k in keys if legal(k) and prices[k][lv[k]]+reserve<=wallet]
            for k in available: avail.setdefault((k,lv[k]+1),sum(counts))
            if not available: break
            def score(k):
              n=lv[k]; priority=goal(k)*55
              bias={'economia':{'E':36,'C':23,'G':9,'F':7},'grattata':{'G':44,'C':20,'E':10,'F':12},'risparmio':{'C':38,'G':12,'E':13,'F':20}}[profile][k[0]]
              late=n>=planned[k]
              # More time must remain for optional ranks; generous economy/player route spends late.
              optional= (94 if profile=='economia' and k in {'E01','E02','E03','E05'} or profile=='grattata' and k[0]=='G' else 28)
              return (optional+bias if late else priority+bias)+(10 if k=='C11' else 0)-math.log1p(prices[k][n])*3
            k=max(available,key=score); c=prices[k][lv[k]]
            if lv[k]>=planned[k] and (profile=='risparmio' or (not lv['C03'] and c>wallet*.20) or (not lv['C05'] and c>wallet*.38) or c>wallet*.80): break
            buy(k);b+=1
        if b>=2:
            bursts+=1
            bought=Counter(k for _,k,level,_,_ in events[-b:] if k in ('E02','E03') and level>1)
            bulk_cash+=int(any(n>=2 for n in bought.values()))
        if final is None and lv['G08'] and lv['F04']:final=t;jolly_left=max(jolly_left,8)
        if t==250:break
        tier=2 if lv['C05'] and wallet>=25 else 1 if lv['C03'] and wallet>=10 else 0
        fee=(0,10,25)[tier]; wallet-=fee
        if first[tier] is None:first[tier]=t+1
        guarantee=tier==2 and jolly_left>0
        gross,streak,j,m=settle(seed,tier,counts[tier],effects(tuple(lv.values())),guarantee,streak)
        if guarantee:jolly_left-=1
        outcome=m if m>=2 else 1 if gross>0 else 0
        outcomes[(tier,outcome)]+=1; gross_outcomes[(tier,outcome)]+=gross
        wallet+=gross;earned+=gross;counts[tier]+=1
        if final is not None and tier==2:
            end_count+=1;end_gold+=gross;j_activated=j_activated or j>0
            if end_count>=8 and end_gold>=3800 and j_activated:
                return dict(first_f=first[1],first_d=first[2],goal=final,total=t+1,wallet=wallet,earned=earned,events=events,bursts=bursts,bulk_cash=bulk_cash,avail=avail,outcomes=outcomes,gross_outcomes=gross_outcomes,complete=True)
    return dict(first_f=first[1],first_d=first[2],goal=final,total=250,wallet=wallet,earned=earned,events=events,bursts=bursts,bulk_cash=bulk_cash,avail=avail,outcomes=outcomes,gross_outcomes=gross_outcomes,complete=False)
def details(runs):
    q=lambda arr,p:round(stats.quantiles(arr,n=100,method='inclusive')[p-1],1) if len(arr)>1 else (arr[0] if arr else None)
    a={}
    for k in ('first_f','first_d','total','goal','wallet','bursts','bulk_cash'):
        vals=[x[k] for x in runs if x[k] is not None]
        a[k]=[q(vals,p) for p in (10,50,90)]
    a['completed']=sum(x['complete'] for x in runs)
    a['n']=len(runs)
    a['bulk_cash_runs']=sum(x['bulk_cash']>0 for x in runs)
    a['ranks']=len(set((k,l) for x in runs for _,k,l,_,_ in x['events']))
    return a
if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--offset',type=int,default=80100);p.add_argument('--count',type=int,default=50);p.add_argument('--out',required=True)
    args=p.parse_args()
    profiles=('script','risparmio','grattata','economia')
    arms={'baseline':base,'prezzi':candidate}
    summary={}; raw={}; rank_rows={}; rank_avail={}; outcome_rows=[]
    for label,prices in arms.items():
      summary[label]={}
      for profile in profiles:
        runs=[run(i,profile,prices) for i in range(args.offset,args.offset+args.count)]
        summary[label][profile]=details(runs)
        for tier in range(3):
          for outcome in range(6):
            outcome_rows.append({'arm':label,'profile':profile,'tier':tier,'outcome':outcome,'n':sum(z['outcomes'][tier,outcome] for z in runs),'gross':sum(z['gross_outcomes'][tier,outcome] for z in runs)})
        for i,z in enumerate(runs,args.offset):
          raw.setdefault((i,profile),{})[label]={k:v for k,v in z.items() if k not in ('events','avail','outcomes','gross_outcomes')}
          for (k,level),t in z['avail'].items(): rank_avail.setdefault((label,profile,k,level),[]).append(t)
          for t,k,level,price,wallet in z['events']:
            rank_rows.setdefault((label,profile,k,level),[]).append(t)
    for x in summary:print(x,{p:{k:v for k,v in z.items() if k in ('first_f','first_d','total','completed','ranks','bursts')} for p,z in summary[x].items()},flush=True)
    with open(args.out,'w') as f:json.dump({'runs':[{ 'seed':i,'strategy':p,**z} for (i,p),z in raw.items()],'summary':summary,'ranks':[{'arm':a,'profile':p,'id':k,'level':l,'n':len(v),'median_tickets':stats.median(v),'n_affordable':len(rank_avail.get((a,p,k,l),[])) if p!='script' else None,'affordable_p50':stats.median(rank_avail[(a,p,k,l)]) if (a,p,k,l) in rank_avail else None} for (a,p,k,l),v in sorted(rank_rows.items())],'outcomes':outcome_rows},f)
