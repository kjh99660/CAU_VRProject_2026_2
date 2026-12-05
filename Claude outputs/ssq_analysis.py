#!/usr/bin/env python3
"""SSQ 전·후 분석.  사용법:  python ssq_analysis.py            (같은 폴더의 CSV 사용)
참가자를 추가하려면 ssq_raw.csv 에 id 당 pre/post 두 줄을 붙이고 다시 실행.
필요: numpy pandas scipy matplotlib"""
import itertools, sys
from pathlib import Path
import numpy as np, pandas as pd
from scipy import stats
import matplotlib; matplotlib.use('Agg')
import matplotlib.pyplot as plt
from matplotlib import font_manager

HERE = Path(__file__).resolve().parent
OUT = HERE / 'results'; OUT.mkdir(exist_ok=True)
have = {f.name for f in font_manager.fontManager.ttflist}
for fn in ['Malgun Gothic','AppleGothic','NanumGothic','Noto Sans CJK KR','Noto Sans CJK JP','Noto Sans CJK HK']:
    if fn in have: plt.rcParams['font.family'] = fn; break
plt.rcParams.update({'axes.unicode_minus':False,'axes.spines.top':False,'axes.spines.right':False,
                     'axes.grid':True,'grid.alpha':.25,'axes.axisbelow':True,'savefig.dpi':160})
PRE, POST = '#2a78d6', '#eb6834'

ITEMS = ['전반적 불편감','피로감','두통','눈의 피로','초점 맞추기 어려움','침 증가','땀','메스꺼움','집중 어려움',
         '머리가 무거움','시야 흐림','어지러움(눈 뜸)','어지러움(눈 감음)','현기증','배 속 불편함','트림']
MAP = {'N':[1,6,7,8,9,15,16], 'O':[1,2,3,4,5,9,11], 'D':[5,8,10,11,12,13,14]}
W = {'N':9.54,'O':7.58,'D':13.92}; WTS = 3.74
SCALES = ['TS','N','O','D']
NAMES = {'TS':'총점(TS)','N':'메스꺼움(N)','O':'눈의 피로(O)','D':'방향감각 상실(D)'}
Q = [f'Q{i}' for i in range(1,17)]

def load(sensitivity=False):
    df = pd.read_csv(HERE/'ssq_raw.csv', encoding='utf-8-sig')
    if sensitivity:
        for r in pd.read_csv(HERE/'ssq_sensitivity_overrides.csv', encoding='utf-8-sig').itertuples():
            m = (df.id==r.id)&(df.time==r.time)
            assert m.sum()==1 and df.loc[m,r.item].iloc[0]==r.original
            df.loc[m,r.item] = r.changed
    assert df[Q].notna().all().all(), '빈칸이 있습니다'
    assert df[Q].isin([0,1,2,3]).all().all(), '0~3 범위를 벗어난 값이 있습니다'
    assert (df.groupby('id').time.apply(lambda s: sorted(s)==['post','pre'])).all(), 'id 마다 pre/post 한 줄씩 필요'
    return df

def score(df):
    s = df[['id','time']].copy(); raw = 0
    for k,items in MAP.items():
        r = df[[f'Q{i}' for i in items]].sum(axis=1); s[k] = r*W[k]; raw = raw + r
    s['TS'] = raw*WTS
    wide = {k: s.pivot(index='id',columns='time',values=k)[['pre','post']] for k in SCALES}
    for k in SCALES: wide[k]['diff'] = (wide[k].post - wide[k].pre).round(6)
    for k in SCALES: wide[k][['pre','post']] = wide[k][['pre','post']].round(6)
    return wide

def describe(wide):
    rows=[]
    for k in SCALES:
        for t,lab in [('pre','전'),('post','후'),('diff','차이')]:
            x = wide[k][t].to_numpy(); q1,q3 = np.percentile(x,[25,75])
            rows.append(dict(척도=k,시점=lab,n=len(x),평균=x.mean(),SD=x.std(ddof=1),중앙값=np.median(x),
                             Q1=q1,Q3=q3,IQR=q3-q1,최소=x.min(),최대=x.max()))
    return pd.DataFrame(rows)

def wilcoxon_exact(d):
    """0 차이는 제외, 동순위는 평균순위. 부호 전부를 나열한 정확 양측 p."""
    nz = d[np.abs(d)>1e-9]; m = len(nz)
    if m == 0: return dict(m=0,Wp=0,Wm=0,W=0,p=1.0,z=0.0,rb=0.0)
    rk = stats.rankdata(np.abs(nz).round(6)); Wp = rk[nz>0].sum(); Wm = rk[nz<0].sum(); T = rk.sum()
    if m <= 20:
        signs = np.array(list(itertools.product([0,1],repeat=m)))
        dist = signs @ rk
        p = np.mean(np.abs(dist - T/2) >= abs(Wp - T/2) - 1e-9)
    else:
        p = stats.wilcoxon(nz, correction=False, method='approx').pvalue
    var = (rk**2).sum()/4  # 동순위 반영 분산
    z = (Wp - T/2)/np.sqrt(var)
    return dict(m=m,Wp=Wp,Wm=Wm,W=min(Wp,Wm),p=float(p),z=z,rb=(Wp-Wm)/T)

def holm(p):
    p = np.asarray(p,float); order = np.argsort(p); adj = np.empty_like(p); run = 0
    for i,j in enumerate(order):
        run = max(run, (len(p)-i)*p[j]); adj[j] = min(run,1)
    return adj

def dz_ci(t, n):
    """dz 의 95% CI (비중심 t 분포 역산)"""
    from scipy.optimize import brentq
    f = lambda nc, q: stats.nct.cdf(t, n-1, nc) - q
    return tuple(brentq(f, t-12, t+12, args=(q,))/np.sqrt(n) for q in (.975,.025))

def test(wide):
    rows=[]
    for k in SCALES:
        d = wide[k]['diff'].to_numpy(); n=len(d); md=d.mean(); sd=d.std(ddof=1)
        sw = stats.shapiro(d); tt = stats.ttest_rel(wide[k].post, wide[k].pre)
        h = stats.t.ppf(.975,n-1)*sd/np.sqrt(n); w = wilcoxon_exact(d); lo,hi = dz_ci(tt.statistic,n)
        rows.append(dict(척도=k,n=n,평균차=md,CI하=md-h,CI상=md+h,SW_W=sw.statistic,SW_p=sw.pvalue,
            t=tt.statistic,df=n-1,t_p=tt.pvalue,dz=md/sd,dz하=lo,dz상=hi,
            W=w['W'],W_plus=w['Wp'],W_minus=w['Wm'],비영쌍=w['m'],z=w['z'],w_p=w['p'],
            r=abs(w['z'])/np.sqrt(w['m']) if w['m'] else 0, rank_biserial=w['rb'],
            주검정='윌콕슨' if sw.pvalue<.05 else 't-검정'))
    r = pd.DataFrame(rows); sub = r.척도!='TS'
    r['주_p'] = np.where(r.주검정=='윌콕슨', r.w_p, r.t_p)
    for c in ['t_p','w_p','주_p']:
        r[c+'_holm'] = np.nan; r.loc[sub,c+'_holm'] = holm(r.loc[sub,c])
    return r

def items_table(df):
    a = df[df.time=='pre'].set_index('id')[Q].sort_index(); b = df[df.time=='post'].set_index('id')[Q].sort_index()
    d = b-a
    return pd.DataFrame(dict(문항=Q,증상=ITEMS,전_평균=a.mean().values,후_평균=b.mean().values,평균변화=d.mean().values,
        합계변화=d.sum().values,오른_사람=(d>0).sum().values,내린_사람=(d<0).sum().values,후_증상있음=(b>0).sum().values)
        ).sort_values(['평균변화','오른_사람'],ascending=False, kind='stable')

def category(v):
    return '무시할 수준(<5)' if v<5 else '최소(5~10)' if v<10 else '뚜렷(10~15)' if v<15 else '우려(15~20)' if v<=20 else '나쁨(>20)'

def outliers(wide):
    rows=[]
    for k in SCALES:
        for t in ['pre','post','diff']:
            x=wide[k][t]; q1,q3=np.percentile(x,[25,75]); i=q3-q1
            for pid,v in x[(x<q1-1.5*i-1e-9)|(x>q3+1.5*i+1e-9)].items(): rows.append(dict(척도=k,시점=t,id=pid,값=v))
    return pd.DataFrame(rows,columns=['척도','시점','id','값'])

def figures(wide, it, res):
    n = len(wide['TS'])
    fig,axes = plt.subplots(1,4,figsize=(13,4.6))
    for ax,k in zip(axes,SCALES):
        w=wide[k]
        bp=ax.boxplot([w.pre,w.post],positions=[0,1],widths=.45,patch_artist=True,showfliers=False,medianprops=dict(color='#111',lw=2))
        for box,c in zip(bp['boxes'],[PRE,POST]): box.set(facecolor=c,alpha=.3,edgecolor=c)
        rng=np.random.default_rng(1); j=rng.uniform(-.07,.07,len(w))
        for jj,(a,b) in zip(j,w[['pre','post']].to_numpy()):
            ax.plot([jj,1+jj],[a,b],color='#666',lw=.9,alpha=.55,zorder=3)
            ax.scatter([jj,1+jj],[a,b],c=[PRE,POST],s=28,edgecolors='white',lw=.8,zorder=4)
        ax.plot([0,1],[w.pre.mean(),w.post.mean()],'D--',color='#111',ms=7,zorder=5,label='평균')
        ax.set_xticks([0,1],['전','후']); ax.set_title(NAMES[k])
    axes[0].set_ylabel('SSQ 환산 점수'); axes[0].legend(frameon=False)
    fig.suptitle(f'체험 전·후 SSQ (n={n}, 선 = 같은 사람, 척도마다 세로축 범위 다름)')
    fig.tight_layout(); fig.savefig(OUT/'fig1_prepost_box.png'); plt.close(fig)

    fig,ax=plt.subplots(figsize=(8,4.8)); ks=['N','O','D','TS']; x=np.arange(4)
    for off,t,c,lab in [(-.19,'pre',PRE,'전'),(.19,'post',POST,'후')]:
        m=[wide[k][t].mean() for k in ks]; e=[stats.t.ppf(.975,n-1)*wide[k][t].std(ddof=1)/np.sqrt(n) for k in ks]
        low=[min(a,b) for a,b in zip(m,e)]
        ax.bar(x+off,m,.36,color=c,label=lab,yerr=[low,e],error_kw=dict(ecolor='#444',capsize=4,lw=1))
        for xx,v,ee in zip(x+off,m,e): ax.text(xx,v+ee+.6,f'{v:.1f}',ha='center',fontsize=9)
    ax.set_xticks(x,[NAMES[k] for k in ks]); ax.set_ylabel('평균 점수'); ax.legend(frameon=False)
    ax.set_title(f'척도별 평균 (n={n}, 오차막대 = 각 평균의 95% CI, 0 아래는 자름)')
    fig.tight_layout(); fig.savefig(OUT/'fig2_subscale_bar.png'); plt.close(fig)

    fig,axes=plt.subplots(2,4,figsize=(13,6))
    for i,k in enumerate(SCALES):
        d=wide[k]['diff'].to_numpy(); p=res.set_index('척도').loc[k,'SW_p']
        axes[0,i].hist(d,bins=7,color=PRE,edgecolor='white'); axes[0,i].set_title(f'{NAMES[k]}\nShapiro-Wilk p={p:.3f}')
        (q,v),(s,b,_)=stats.probplot(d,dist='norm'); axes[1,i].scatter(q,v,color=PRE,s=30,edgecolors='white')
        axes[1,i].plot(q,s*q+b,color='#444',lw=1); axes[1,i].set_xlabel('정규분포 이론 분위수')
    axes[0,0].set_ylabel('인원'); axes[1,0].set_ylabel('차이(후−전)')
    fig.suptitle(f'차이 점수의 히스토그램과 Q-Q 플롯 (n={n})'); fig.tight_layout(); fig.savefig(OUT/'fig3_normality.png'); plt.close(fig)

    s=it.iloc[::-1]
    fig,ax=plt.subplots(figsize=(8,6))
    ax.barh(s.증상,s.평균변화,color=np.where(s.평균변화>0,POST,PRE))
    for y,(v,u,dn) in enumerate(zip(s.평균변화,s.오른_사람,s.내린_사람)):
        ax.text(1.02,y,f'↑{u}명  ↓{dn}명',transform=ax.get_yaxis_transform(),va='center',fontsize=9)
    ax.axvline(0,color='#222',lw=1); ax.set_xlabel('문항 원점수 평균 변화 (후−전, 0~3점 척도)')
    ax.set_title(f'문항별 변화 (n={n})'); fig.tight_layout(); fig.savefig(OUT/'fig4_items.png'); plt.close(fig)

def run(sens=False):
    df=load(sens); wide=score(df); return df,wide,describe(wide),test(wide),items_table(df)

if __name__=='__main__':
    pd.set_option('display.width',250); pd.set_option('display.max_columns',50)
    df,wide,desc,res,it=run(False)
    per=pd.concat({k:wide[k] for k in SCALES},axis=1); per.columns=[f'{a}_{b}' for a,b in per.columns]
    per['후TS_구간']=wide['TS'].post.map(category)
    for name,t in [('scores_by_person',per.reset_index()),('descriptives',desc),('tests',res),('items',it),('outliers',outliers(wide))]:
        t.round(4).to_csv(OUT/f'{name}.csv',index=False,encoding='utf-8-sig')
        print(f'\n=== {name}\n',t.round(4).to_string(index=False))
    figures(wide,it,res)
    t=wide['TS']
    print('\n후 TS 구간:',per.후TS_구간.value_counts().to_dict())
    print('전 TS 구간:',t.pre.map(category).value_counts().to_dict())
    for lab,m in [('증가',t['diff']>0),('감소',t['diff']<0),('동일',t['diff']==0)]: print(lab,{i:round(v,2) for i,v in t['diff'][m].items()})
    print('전 증상 있는 사람', int((t.pre>0).sum()))
    if (HERE/'ssq_sensitivity_overrides.csv').exists():
        _,w2,d2,r2,i2=run(True)
        r2.round(4).to_csv(OUT/'tests_sensitivity.csv',index=False,encoding='utf-8-sig')
        d2.round(4).to_csv(OUT/'descriptives_sensitivity.csv',index=False,encoding='utf-8-sig')
        print('\n=== sensitivity tests\n',r2.round(4).to_string(index=False))
        print(d2.round(2).to_string(index=False)); print(i2.head(6).to_string(index=False))
    loo=[t['diff'].drop(i).mean() for i in t.index]
    print('\nleave-one-out TS 평균차 범위',round(min(loo),2),round(max(loo),2), {i:round(t['diff'].drop(i).mean(),2) for i in t.index})
    print('\n=== 15명 시나리오 (가정값)')
    d=t['diff'].to_numpy()
    for add in [0,d.mean(),-15,15,37.4,75]:
        z=np.r_[d,[add]*3]; h=stats.t.ppf(.975,len(z)-1)*z.std(ddof=1)/np.sqrt(len(z))
        print(f'추가 3명 차이={add:6.1f}: 평균 {z.mean():.2f} CI [{z.mean()-h:.2f},{z.mean()+h:.2f}] t p={stats.ttest_1samp(z,0).pvalue:.3f} W p={wilcoxon_exact(z)["p"]:.3f} SW p={stats.shapiro(z).pvalue:.3f}')
