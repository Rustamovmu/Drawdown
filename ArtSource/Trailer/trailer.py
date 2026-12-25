"""The trailer, second by second. 80 beats a minute: a bar is 3 seconds."""
LENGTH=73.0
S=lambda take,at,long,frm=0,**k:dict(take=take,at=at,long=long,**{'from':frm},**k)
SHOTS=[
 S('a1_lake',0,4.5,.0,**{'in':.5,'over':.5}), S('a2_walks_in',4.5,4.5,0,**{'in':.5,'mix':1}),
 S('a3b_records_near',9,3,0), S('a3_records',12,1.5,1.2),
 S('b1_crossing',13.5,4.5,.2), S('b2_he_comes',18,3,1.4), S('b3_he_is_near',21,1.5,.2), S('b4_the_lure',22.5,3,.2),
 # black: he has heard it
 S('e3_dogs',27,3,.5), S('e1_wire',30,1.5,.2), S('e2_scream',31.5,1.5,.1), S('c1_main_street',33,1.5,.3), S('c2_stag',34.5,3,.0),
 S('d1_hill_rises',37.5,3,.6,speed=1.25), S('d2_giant_walks',40.5,1.5,0), S('h1_drowned',42,1.5,.6), S('d3_giant_smashes',43.5,1.5,0),
 S('f1_tenant',46.5,3,.2,**{'in':.4}), S('f2_echo',49.5,3,.3), S('f3_echo_turns',52.5,1.5,.1),
 S('g1_moon',54,3,0,**{'in':.6}), S('g2_lamp',57,3,.1), S('g3_key',60,1.5,.4), S('g4_as_played',61.5,1.5,1.8), S('night',63,3),
 S('g1_moon',66,6.5,3,speed=.45,dim=.55,**{'in':.4,'out':1.0}),
]
T=lambda words,at,long,down=0,**k:dict(words=words,at=at,long=long,down=down,**k)
WORDS=[
 T('1_drained',.7,3.4,.24), T('2_years',5.2,3.5,.26,shade=.5), T('3_lights',9.5,2.3,-.32),
 T('4_listens',18.4,2.4,.30), T('5_hear',22.7,2.0,-.33),
 T('6_shot',25.65,1.3,0,shade=0), T('7_bell',30.1,2.5,.26,shade=.5),
 T('8_friends',49.9,2.5,.30,shade=.5), T('9_night',54.6,2.3,.22), T('10_keys',57.4,2.4,.33), T('11_twice',63.3,2.6,.38,shade=.7),
 T('12_title',66.5,5.6,-.06,shade=.3), T('13_free',69.0,3.1,.27,shade=0),
]
