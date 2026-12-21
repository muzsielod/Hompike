#!/usr/bin/env python3
"""Apply anatomy and behavior refinements to the decompressed GLB generator."""
from pathlib import Path

path = Path(__file__).with_name("generate_hompike_glb.py")
source = path.read_text(encoding="utf-8")

def replace_once(old: str, new: str, label: str) -> None:
    global source
    count = source.count(old)
    if count != 1:
        raise SystemExit(f"{label}: expected exactly one matching source block, found {count}")
    source = source.replace(old, new, 1)

replace_once(
'''    {"name":"Crown fleck", "pbrMetallicRoughness":{"baseColorFactor":[0.45,0.40,0.34,1],"metallicFactor":0.0,"roughnessFactor":0.5},"doubleSided":True},
]''',
'''    {"name":"Crown fleck", "pbrMetallicRoughness":{"baseColorFactor":[0.45,0.40,0.34,1],"metallicFactor":0.0,"roughnessFactor":0.5},"doubleSided":True},
    {"name":"Soft pink tongue", "pbrMetallicRoughness":{"baseColorFactor":[0.40,0.105,0.12,1],"metallicFactor":0.0,"roughnessFactor":0.62},"doubleSided":True},
]''', "tongue material")

replace_once(
'''    ("head", "neck", (1.77,1.54,0.0)),
    ("ear_near", "head", (1.62,1.76,0.29)),''',
'''    ("head", "neck", (1.77,1.54,0.0)),
    ("tongue", "head", (2.76,1.17,0.0)),
    ("ear_near", "head", (1.62,1.76,0.29)),''', "tongue bone")

replace_once(
'''AXIAL=[(-1.55,"pelvis"),(-0.75,"spine_rear"),(-0.08,"spine_mid"),(0.67,"chest"),(1.24,"neck"),(1.88,"head")]''',
'''AXIAL=[(-1.55,"pelvis"),(-0.75,"spine_rear"),(-0.08,"spine_mid"),(0.67,"chest"),(1.24,"neck"),(1.88,"head")]

def body_weight(p):
    """Blend torso underside into all four upper legs at the anatomical roots."""
    x,y,z = map(float,p)
    base = blend_x_weights(x,AXIAL)
    underside = float(np.clip((0.94-y)/0.38,0.0,1.0))
    front = 0.48 * math.exp(-((x-0.98)/0.52)**2 * 1.65) * underside
    hind  = 0.46 * math.exp(-((x+1.17)/0.48)**2 * 1.75) * underside
    near = float(np.clip((z+0.22)/0.44,0.0,1.0))
    additions = [
        ("front_upper_near", front*near),
        ("front_upper_far", front*(1.0-near)),
        ("hind_upper_near", hind*near),
        ("hind_upper_far", hind*(1.0-near)),
    ]
    total = sum(weight for _,weight in additions)
    result = [(bone,weight*(1.0-total)) for bone,weight in base]
    result.extend((bone,weight) for bone,weight in additions if weight>1e-7)
    return result''', "torso/leg shared skin weights")

replace_once(
'''],"Smooth black coat",lambda p:blend_x_weights(p[0],AXIAL),rings=44,per_span=7)''',
'''],"Smooth black coat",lambda p:body_weight(p),rings=44,per_span=7)''', "torso underside uses limb weights")

replace_once(
'''# A very small, low-contrast white fleck exactly on the crown between the ears.
ellipsoid((1.72,1.985,0),(0.014,0.004,0.012),"Crown fleck","head",seg=20,rings=12)

# No chest bib: preserve the classic clean black saddle and tan face/leg points.

# Four short, gently angled legs, with tapered forearms/hocks and shaped paws.
for kind,side in [("front",1),("front",-1),("hind",1),("hind",-1)]:
    if kind=="front":
        upper=f"front_upper_{'near' if side>0 else 'far'}"; lower=f"front_lower_{'near' if side>0 else 'far'}"; paw=f"front_paw_{'near' if side>0 else 'far'}"
        path=[(0.99,.80,side*.30,.145,.145),(1.01,.67,side*.31,.125,.125),(1.05,.51,side*.33,.095,.105),(1.07,.35,side*.34,.075,.082),(1.11,.22,side*.35,.060,.070)]
        pawcenter=(1.16,.115,side*.36); praw=(.155,.082,.102)
    else:
        upper=f"hind_upper_{'near' if side>0 else 'far'}"; lower=f"hind_lower_{'near' if side>0 else 'far'}"; paw=f"hind_paw_{'near' if side>0 else 'far'}"
        path=[(-1.16,.77,side*.29,.22,.20),(-1.25,.65,side*.30,.205,.18),(-1.36,.51,side*.32,.135,.13),(-1.40,.34,side*.34,.085,.09),(-1.34,.21,side*.35,.065,.075)]
        pawcenter=(-1.27,.115,side*.36); praw=(.17,.082,.105)
    loft(path,"Smooth black coat",lambda p,u=upper,l=lower,pw=paw:leg_weight(u,l,pw,p),rings=24,per_span=7)
    ellipsoid(pawcenter,praw,"Warm tan markings",paw,seg=24,rings=16)
    # Tiny dark nails are visible only as subtle tips on the front of each paw.
    for toe in (-1,0,1):
        ellipsoid((pawcenter[0]+.13,pawcenter[1]-.018,pawcenter[2]+toe*.046),(.021,.013,.014),"Nose leather",paw,seg=14,rings=8)''',
'''# A very small, low-contrast white fleck exactly on the crown between the ears.
ellipsoid((1.72,1.985,0),(0.014,0.004,0.012),"Crown fleck","head",seg=20,rings=12)

# Tongue is tucked inside the lower lip at rest. Its own child bone lets the
# grooming clip extend it in short, repeated licking strokes.
ellipsoid((2.79,1.205,0),(0.070,0.018,0.034),"Soft pink tongue","tongue",seg=20,rings=12)

# No chest bib: preserve the classic clean black saddle and tan face/leg points.

def attachment_weight(parent, limb, p):
    # Front shoulders meet a chest/neck blend; rear hips meet the pelvis.
    t=np.clip((0.90-p[1])/(0.90-0.32),0.0,1.0)
    t=t*t*(3.0-2.0*t)
    if parent == "chest":
        return [("chest",0.44*(1.0-t)),("neck",0.56*(1.0-t)),(limb,t)]
    return [(parent,1.0-t),(limb,t)]

# Each leg is built from two overlapping, independently weighted segments plus
# a paw. The elbow/hock cap overlaps both segments so no seam opens during bends.
for kind,side in [("front",1),("front",-1),("hind",1),("hind",-1)]:
    if kind=="front":
        tag='near' if side>0 else 'far'
        upper=f"front_upper_{tag}"; lower=f"front_lower_{tag}"; paw=f"front_paw_{tag}"
        upper_path=[
            (.92,.93,side*.28,.205,.190),
            (.98,.82,side*.30,.180,.170),
            (1.02,.60,side*.32,.112,.116),
            (1.04,.42,side*.34,.088,.094)]
        lower_path=[
            (1.04,.45,side*.34,.098,.100),
            (1.06,.32,side*.35,.080,.086),
            (1.11,.20,side*.355,.061,.071)]
        joint=(1.04,.405,side*.34); joint_r=(.103,.104,.103)
        pawcenter=(1.16,.115,side*.36); praw=(.155,.082,.102)
    else:
        tag='near' if side>0 else 'far'
        upper=f"hind_upper_{tag}"; lower=f"hind_lower_{tag}"; paw=f"hind_paw_{tag}"
        upper_path=[
            (-1.12,.93,side*.28,.255,.225),
            (-1.17,.75,side*.30,.215,.195),
            (-1.30,.52,side*.32,.145,.135),
            (-1.39,.40,side*.34,.098,.101)]
        lower_path=[
            (-1.39,.44,side*.34,.105,.105),
            (-1.35,.30,side*.35,.082,.088),
            (-1.29,.19,side*.355,.064,.073)]
        joint=(-1.39,.385,side*.34); joint_r=(.118,.112,.112)
        pawcenter=(-1.27,.115,side*.36); praw=(.17,.082,.105)

    # The upper segment blends from the torso bone into the upper-leg bone
    # over its first section. This keeps the shoulder/hip skin continuously attached.
    root_parent = "chest" if kind == "front" else "pelvis"
    # Add a broad, blended shoulder/hip cuff where the leg enters the torso.
    # It overlaps the underside of the body and the first upper-leg section.
    if kind == "front":
        shoulder_center = (0.96,0.72,side*0.29)
        shoulder_radii = (0.24,0.245,0.185)
    else:
        shoulder_center = (-1.17,0.70,side*0.29)
        shoulder_radii = (0.28,0.25,0.195)
    if kind == "front":
        cuff_weights = [("chest",0.23),("neck",0.29),(upper,0.48)]
    else:
        cuff_weights = [(root_parent,0.52),(upper,0.48)]
    ellipsoid(shoulder_center,shoulder_radii,"Smooth black coat",upper,
              seg=26,rings=18,
              weight_fn=lambda p,w=cuff_weights:w)
    loft(upper_path,"Smooth black coat",
         lambda p,b=upper,par=root_parent:attachment_weight(par,b,p),rings=24,per_span=7)
    loft(lower_path,"Warm tan markings",
         lambda p,b=lower:[(b,1.0)],rings=24,per_span=7)
    # This joint is weighted to the lower segment and intentionally overlaps
    # the upper segment: rotation cannot pull the two visible pieces apart.
    ellipsoid(joint,joint_r,"Warm tan markings",lower,seg=24,rings=16,
              weight_fn=lambda p,u=upper,l=lower:[(u,0.50),(l,0.50)])
    ellipsoid(pawcenter,praw,"Warm tan markings",paw,seg=24,rings=16)

    # Tiny dark nails are visible only as subtle tips on the front of each paw.
    for toe in (-1,0,1):
        ellipsoid((pawcenter[0]+.13,pawcenter[1]-.018,pawcenter[2]+toe*.046),(.021,.013,.014),"Nose leather",paw,seg=14,rings=8)''',
"two-piece leg geometry")

replace_once(
'''def pose_walk(t):
    ph=2*math.pi*t/1.15
    a={b[0]:0.0 for b in BONES}
    a['spine_rear']=2.0*math.sin(ph*2); a['spine_mid']=-2.2*math.sin(ph*2); a['chest']=1.8*math.sin(ph*2+0.3)
    a['neck']=-1.8+1.5*math.sin(ph); a['head']=1.0*math.sin(ph+0.3)
    a['ear_near']=5*math.sin(ph+0.9); a['ear_far']=-4.5*math.sin(ph+0.9)
    # Diagonal pairs alternate, with short, grounded strides.
    for n,off,amp in [('front_upper_near',0,20),('front_upper_far',math.pi,20),('hind_upper_near',math.pi,23),('hind_upper_far',0,23)]: a[n]=amp*math.sin(ph+off)
    a['front_lower_near']=max(0, -a['front_upper_near'])*.72; a['front_lower_far']=max(0,-a['front_upper_far'])*.72
    a['hind_lower_near']=max(0,a['hind_upper_near'])*.62; a['hind_lower_far']=max(0,a['hind_upper_far'])*.62
    a['tail_1']=4*math.sin(ph*.7); a['tail_2']=10*math.sin(ph*.7+.4); a['tail_3']=12*math.sin(ph*.7+.8)
    return a,0.0''',
'''def pose_walk(t):
    # Four complete cycles are exported as one clip. The state machine leaves
    # the clip at its neutral phase, so the next behavior never interrupts a step.
    ph=2*math.pi*t/1.35
    a={b[0]:0.0 for b in BONES}
    a['spine_rear']=1.0*math.sin(ph*2.0)
    a['spine_mid']=-1.1*math.sin(ph*2.0)
    a['chest']=0.8*(math.sin(ph*2.0+0.3)-math.sin(0.3))
    a['neck']=1.2*math.sin(ph)
    a['head']=1.0*(math.sin(ph+0.3)-math.sin(0.3))
    a['ear_near']=3.0*(math.sin(ph+0.9)-math.sin(0.9))
    a['ear_far']=-2.7*(math.sin(ph+0.9)-math.sin(0.9))

    pairs=[
        ("front_upper_near",0.0,15.0,"front_lower_near","front_paw_near"),
        ("front_upper_far",math.pi,15.0,"front_lower_far","front_paw_far"),
        ("hind_upper_near",math.pi,18.0,"hind_lower_near","hind_paw_near"),
        ("hind_upper_far",0.0,18.0,"hind_lower_far","hind_paw_far"),
    ]
    for upper,offset,amplitude,lower,paw in pairs:
        stride=math.sin(ph+offset)
        recovery=max(0.0,math.sin(ph+offset))
        a[upper]=amplitude*stride
        # A modest elbow/stifle bend during the forward recovery phase.
        a[lower]=13.0*recovery
        # Counter-rotate the paw against both leg segments to preserve a level pad.
        a[paw]=-(a[upper]+a[lower])*0.78

    # Tail motion is slower than the feet but completes one cycle across 4 strides.
    slow=ph*0.25
    a['tail_1']=2.5*(math.sin(slow+0.3)-math.sin(0.3))
    a['tail_2']=5.5*(math.sin(slow+0.5)-math.sin(0.5))
    a['tail_3']=7.0*(math.sin(slow+0.7)-math.sin(0.7))
    return a,0.0''',
"natural walking gait")

replace_once(
'''    a['front_upper_near']=-17+2*math.sin(t*4.2); a['front_lower_near']=68+3*math.sin(t*4.2)
    a['front_paw_near']=-13''',
'''    # Flex the near foreleg back toward the chest, not forward in front of the nose.
    paw_lift=math.sin(math.pi*min(max(t/0.9,0.0),1.0))**2
    a['front_upper_near']=-2.0-11.0*paw_lift
    a['front_lower_near']=4.0-69.0*paw_lift
    a['front_paw_near']=14.0*paw_lift''', "brief sniff paw lift")

replace_once(
'''def pose_reaction(t):
    a={b[0]:0.0 for b in BONES}
    a['neck']=2+1.5*math.sin(t*3.5); a['head']=-6+2.0*math.sin(t*3.6)
    a['ear_near']=-10+5*math.sin(t*5); a['ear_far']=8-4*math.sin(t*5)
    a['front_upper_near']=-4; a['front_upper_far']=-4
    a['tail_1']=5*math.sin(t*8); a['tail_2']=12*math.sin(t*8+.4); a['tail_3']=14*math.sin(t*8+.7)
    return a,0.0

CLIPS={"Standing":(3.2,pose_idle),"Walking":(1.15,pose_walk),"Sitting":(2.0,pose_sit),"Sleeping":(4.0,pose_sleep),"Sniffing":(2.4,pose_sniff),"MouseReaction":(1.8,pose_reaction)}''',
'''def pose_reaction(t):
    a={b[0]:0.0 for b in BONES}
    a['neck']=2+1.5*math.sin(t*3.5); a['head']=-6+2.0*math.sin(t*3.6)
    a['ear_near']=-10+5*math.sin(t*5); a['ear_far']=8-4*math.sin(t*5)
    a['front_upper_near']=-4; a['front_upper_far']=-4
    a['tail_1']=5*math.sin(t*8); a['tail_2']=12*math.sin(t*8+.4); a['tail_3']=14*math.sin(t*8+.7)
    return a,0.0

def pose_groom(t):
    a={b[0]:0.0 for b in BONES}
    # Supported crouch: round the back and lower the chest while the neck flexes.
    # Head yaw turns the muzzle toward the rear flank; pitch remains modest so
    # the skull stays upright rather than rolling upside down.
    a['spine_rear']=-8.0+1.0*math.sin(t*1.7)
    a['spine_mid']=20.0+1.5*math.sin(t*1.7+0.4)
    a['chest']=10.0+1.0*math.sin(t*1.7+0.8)
    a['neck']=-35.0+2.5*math.sin(t*2.6)
    a['head']=-15.0+4.0*math.sin(t*5.2)
    a['head_yaw']=-145.0+4.0*math.sin(t*3.1)
    a['ear_near']=9+5.0*math.sin(t*4.1)
    a['ear_far']=-7-4.0*math.sin(t*4.1)
    # Front feet remain planted. Rear joints flex slightly to support the curl.
    a['front_upper_near']=-3; a['front_lower_near']=8
    a['front_upper_far']=-3; a['front_lower_far']=8
    a['hind_upper_near']=12; a['hind_lower_near']=-20
    a['hind_upper_far']=12; a['hind_lower_far']=-20
    a['tail_1']=14+2*math.sin(t*4.0)
    a['tail_2']=12+4*math.sin(t*4.0+.4)
    a['tail_3']=9+5*math.sin(t*4.0+.8)
    # Short tongue flicks rather than a permanently protruding tongue.
    a['tongue']=10+20*max(0.0,math.sin(t*8.5))
    return a,0.0

def pose_track(t):
    a={b[0]:0.0 for b in BONES}
    # Nose-down scent work: slow, deliberate head sweeps and tiny creeping steps.
    a['neck']=-20.0+2.5*math.sin(t*2.0)
    a['head']=-24.0+3.0*math.sin(t*3.4)
    a['head_yaw']=17.0*math.sin(t*1.55)
    a['spine_mid']=2.0*math.sin(t*1.2)
    a['chest']=-2.0+1.0*math.sin(t*1.2)
    for upper,lower,paw,phase in [
        ("front_upper_near","front_lower_near","front_paw_near",0.0),
        ("front_upper_far","front_lower_far","front_paw_far",math.pi),
        ("hind_upper_near","hind_lower_near","hind_paw_near",math.pi),
        ("hind_upper_far","hind_lower_far","hind_paw_far",0.0)]:
        step=math.sin(t*2.8+phase)
        a[upper]=5.0*step
        a[lower]=4.0*max(0.0,math.cos(t*2.8+phase))
        a[paw]=-(a[upper]+a[lower])*0.72
    a['tail_1']=2.5*math.sin(t*1.4)
    a['tail_2']=4.0*math.sin(t*1.4+0.4)
    a['tail_3']=5.0*math.sin(t*1.4+0.7)
    return a,0.0

def pose_dig(t):
    a={b[0]:0.0 for b in BONES}
    # Alternating rapid forepaw strokes with the hindquarters braced.
    stroke=math.sin(t*10.0)
    near=max(0.0,stroke)
    far=max(0.0,-stroke)
    a['spine_rear']=2.0
    a['spine_mid']=3.0+0.6*math.sin(t*5.0)
    a['chest']=-7.0
    a['neck']=-25.0
    a['head']=-19.0+2.0*math.sin(t*5.0)
    a['front_upper_near']=17.0*near-3.0
    a['front_upper_far']=17.0*far-3.0
    a['front_lower_near']=24.0*near
    a['front_lower_far']=24.0*far
    a['front_paw_near']=-(a['front_upper_near']+a['front_lower_near'])*0.55-11.0
    a['front_paw_far']=-(a['front_upper_far']+a['front_lower_far'])*0.55-11.0
    a['hind_upper_near']=4.0; a['hind_upper_far']=4.0
    a['hind_lower_near']=-4.0; a['hind_lower_far']=-4.0
    a['tail_1']=7.0+2.0*math.sin(t*5.0)
    a['tail_2']=12.0+5.0*math.sin(t*5.0+0.4)
    a['tail_3']=14.0+6.0*math.sin(t*5.0+0.8)
    return a,0.0

def pose_stretch(t):
    a={b[0]:0.0 for b in BONES}
    # Play-bow stretch: chest low, forelegs reaching, hindquarters braced.
    a['spine_rear']=-7.0
    a['spine_mid']=9.0
    a['chest']=-17.0
    a['neck']=-17.0
    a['head']=-13.0
    for side in ("near","far"):
        a[f'front_upper_{side}']=20.0
        a[f'front_lower_{side}']=-9.0
        a[f'front_paw_{side}']=-(a[f'front_upper_{side}']+a[f'front_lower_{side}'])*0.75
        a[f'hind_upper_{side}']=-10.0
        a[f'hind_lower_{side}']=8.0
        a[f'hind_paw_{side}']=-(a[f'hind_upper_{side}']+a[f'hind_lower_{side}'])*0.75
    a['tail_1']=5.0; a['tail_2']=8.0; a['tail_3']=10.0
    return a,0.0

def pose_shake(t):
    a={b[0]:0.0 for b in BONES}
    shake=math.sin(t*24.0)
    a['spine_rear']=3.0*shake
    a['spine_mid']=-4.0*shake
    a['chest']=3.5*math.sin(t*24.0+0.35)
    a['neck']=7.0*shake
    a['head']=13.0*math.sin(t*24.0+0.55)
    a['head_yaw']=5.0*math.sin(t*21.0)
    a['ear_near']=22.0*math.sin(t*24.0+0.7)
    a['ear_far']=-20.0*math.sin(t*24.0+0.7)
    a['tail_1']=8.0*math.sin(t*12.0)
    a['tail_2']=18.0*math.sin(t*12.0+0.4)
    a['tail_3']=22.0*math.sin(t*12.0+0.8)
    return a,0.0

def pose_ear_scratch(t):
    a={b[0]:0.0 for b in BONES}
    kick=max(0.0,math.sin(t*9.0))
    a['neck']=4.0
    a['head']=8.0+2.0*math.sin(t*2.0)
    a['head_yaw']=12.0
    a['spine_mid']=2.0
    # Lift the near hind paw and flex the hock in short scratching beats.
    a['hind_upper_near']=-42.0
    a['hind_lower_near']=72.0+25.0*kick
    a['hind_paw_near']=-(a['hind_upper_near']+a['hind_lower_near'])*0.55
    a['hind_upper_far']=3.0
    a['hind_lower_far']=-3.0
    a['front_upper_near']=-2.0; a['front_upper_far']=-2.0
    a['front_lower_near']=3.0; a['front_lower_far']=3.0
    a['tail_1']=3.0; a['tail_2']=5.0; a['tail_3']=7.0
    return a,0.0

CLIPS={"Standing":(6.4,pose_idle),"Walking":(5.4,pose_walk),"Sitting":(3.2,pose_sit),"Sleeping":(6.0,pose_sleep),"Sniffing":(3.2,pose_sniff),"MouseReaction":(2.4,pose_reaction),"Grooming":(4.0,pose_groom),"Tracking":(4.8,pose_track),"Digging":(2.4,pose_dig),"Stretching":(3.2,pose_stretch),"ShakeOff":(1.8,pose_shake),"EarScratch":(3.0,pose_ear_scratch)}''',
"grooming animation")

replace_once(
'''    channels.append({"sampler":si,"target":{"node":bone_node_index['pelvis'],"path":"translation"}})
    animations.append({"name":clip_name,"samplers":samplers,"channels":channels})''',
'''    channels.append({"sampler":si,"target":{"node":bone_node_index['pelvis'],"path":"translation"}})

    # Animate both local translations on every clip so a grooming pose always
    # returns cleanly to the normal neck/head and tucked-tongue rest positions.
    head_base=BONE_POS['head']-BONE_POS['neck']
    tongue_base=BONE_POS['tongue']-BONE_POS['head']
    head_translations=[]; tongue_translations=[]
    for t in times:
        if clip_name in ("Grooming","LickingMonitor"):
            envelope=pose_envelope(clip_name,float(t),duration)
            pulse=max(0.0,math.sin(float(t)*8.5))*envelope
            head_reach=0.18 if clip_name=="Grooming" else 0.07
            head_lower=0.10 if clip_name=="Grooming" else 0.05
            tongue_reach=0.13 if clip_name=="Grooming" else 0.22
            tongue_drop=0.025 if clip_name=="Grooming" else 0.05
            head_translations.extend([
                head_base[0]-head_reach*envelope,
                head_base[1]-head_lower*envelope,
                head_base[2]])
            tongue_translations.extend([
                tongue_base[0]+tongue_reach*pulse,
                tongue_base[1]-tongue_drop*pulse,
                tongue_base[2]])
        else:
            head_translations.extend(head_base.tolist())
            tongue_translations.extend(tongue_base.tolist())

    head_acc=add_accessor(struct.pack('<'+'f'*len(head_translations),*head_translations),5126,'VEC3',len(times))
    si=len(samplers); samplers.append({"input":input_acc,"output":head_acc,"interpolation":"LINEAR"})
    channels.append({"sampler":si,"target":{"node":bone_node_index['head'],"path":"translation"}})
    tongue_acc=add_accessor(struct.pack('<'+'f'*len(tongue_translations),*tongue_translations),5126,'VEC3',len(times))
    si=len(samplers); samplers.append({"input":input_acc,"output":tongue_acc,"interpolation":"LINEAR"})
    channels.append({"sampler":si,"target":{"node":bone_node_index['tongue'],"path":"translation"}})

    animations.append({"name":clip_name,"samplers":samplers,"channels":channels})''',
"grooming head/tongue animation channels")

replace_once(
'''animations=[]
for clip_name,(duration,fn) in CLIPS.items():''',
'''animations=[]
def pose_envelope(clip_name,t,duration):
    if clip_name == "Walking":
        return 1.0
    fade=0.32
    def smooth(value):
        value=float(np.clip(value,0.0,1.0))
        return value*value*(3.0-2.0*value)
    return min(smooth(t/fade),smooth((duration-t)/fade))

for clip_name,(duration,fn) in CLIPS.items():''', "neutral-pose action envelope")

replace_once(
'''    for t in times:
        _,offset=fn(float(t)); base=BONE_POS['pelvis']; translations.extend([base[0],base[1]+offset,base[2]])''',
'''    for t in times:
        _,offset=fn(float(t))
        envelope=pose_envelope(clip_name,float(t),duration)
        base=BONE_POS['pelvis']
        translations.extend([base[0],base[1]+offset*envelope,base[2]])''', "fade pelvis offsets")

replace_once(
'''def qz(deg):
    a=math.radians(deg)*0.5
    return [0.0,0.0,math.sin(a),math.cos(a)]''',
'''def qz(deg):
    a=math.radians(deg)*0.5
    return [0.0,0.0,math.sin(a),math.cos(a)]

def qzy(pitch_deg,yaw_deg):
    # Compose local yaw around Y with a modest pitch around Z (glTF x,y,z,w).
    p=math.radians(pitch_deg)*0.5
    y=math.radians(yaw_deg)*0.5
    sp,cp=math.sin(p),math.cos(p)
    sy,cy=math.sin(y),math.cos(y)
    return [-sp*sy,cp*sy,sp*cy,cp*cy]''', "3D grooming head rotation")

replace_once(
'''        for t in times:
            pose,_=fn(float(t)); quats.extend(qz(pose[bone_name]))''',
'''        for t in times:
            pose,_=fn(float(t))
            envelope=pose_envelope(clip_name,float(t),duration)
            pitch=pose[bone_name]*envelope
            if bone_name=="head" and "head_yaw" in pose:
                quats.extend(qzy(pitch,pose.get("head_yaw",0.0)*envelope))
            else:
                quats.extend(qz(pitch))''', "grooming yaw animation")


# Replace the independently swept torso and four independently swept legs with
# a single implicit surface. Its skin weights interpolate from torso bones into
# upper/lower limb bones, so there is no mesh seam to pull open.
replace_once(
'''import gzip, json, math, os, struct, random
from dataclasses import dataclass
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter''',
'''import gzip, json, math, os, struct, random
from dataclasses import dataclass
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter
from skimage.measure import marching_cubes''', "connected mesh dependencies")

replace_once(
'''loft([
    (-1.83,1.00,0.055,0.08),(-1.70,0.98,0.22,0.26),(-1.46,0.94,0.34,0.38),
    (-1.10,0.91,0.375,0.43),(-0.66,0.90,0.36,0.405),(-0.20,0.91,0.35,0.39),
    (0.25,0.94,0.38,0.42),(0.66,0.98,0.42,0.47),(0.98,1.04,0.39,0.43),
    (1.24,1.13,0.30,0.34),(1.43,1.25,0.16,0.20),(1.52,1.30,0.055,0.08)
],"Smooth black coat",lambda p:body_weight(p),rings=44,per_span=7)''',
'''def build_connected_body_and_legs():
    """Create one watertight torso-and-four-legs surface using a smooth SDF union."""
    step=0.032
    xs=np.arange(-1.98,1.66,step,dtype=np.float32)
    ys=np.arange(-0.035,1.60,step,dtype=np.float32)
    zs=np.arange(-0.64,0.645,step,dtype=np.float32)
    X,Y,Z=np.meshgrid(xs,ys,zs,indexing="ij")

    body_x=np.asarray([-1.83,-1.70,-1.46,-1.10,-0.66,-0.20,0.25,0.66,0.98,1.24,1.43,1.52],dtype=np.float32)
    body_y=np.asarray([1.00,0.98,0.94,0.91,0.90,0.91,0.94,0.98,1.04,1.13,1.25,1.30],dtype=np.float32)
    body_ry=np.asarray([0.08,0.22,0.34,0.375,0.36,0.35,0.38,0.42,0.39,0.30,0.16,0.055],dtype=np.float32)
    body_rz=np.asarray([0.08,0.26,0.38,0.43,0.405,0.39,0.42,0.47,0.43,0.34,0.20,0.08],dtype=np.float32)
    cy=np.interp(X,body_x,body_y)
    ry=np.maximum(0.035,np.interp(X,body_x,body_ry))
    rz=np.maximum(0.035,np.interp(X,body_x,body_rz))
    radial=(np.sqrt(((Y-cy)/ry)**2+(Z/rz)**2)-1.0)*np.minimum(ry,rz)
    axial=np.maximum(body_x[0]-X,X-body_x[-1])

    def smooth_min(a,b,k):
        h=np.maximum(k-np.abs(a-b),0.0)/k
        return np.minimum(a,b)-h*h*k*0.25

    def smooth_max(a,b,k):
        return -smooth_min(-a,-b,k)

    field=smooth_max(radial,axial,0.12)

    limb_specs=[]
    for kind,side in [("front",1),("front",-1),("hind",1),("hind",-1)]:
        tag="near" if side>0 else "far"
        if kind=="front":
            parent="chest"
            upper=f"front_upper_{tag}"; lower=f"front_lower_{tag}"; paw=f"front_paw_{tag}"
            path=[
                (0.97,1.075,side*0.285,0.185),
                (0.985,0.84,side*0.305,0.158),
                (1.02,0.60,side*0.325,0.118),
                (1.055,0.395,side*0.345,0.090),
                (1.12,0.205,side*0.355,0.066)]
            paw_center=(1.16,0.115,side*0.36); paw_radii=(0.16,0.085,0.108)
        else:
            parent="pelvis"
            upper=f"hind_upper_{tag}"; lower=f"hind_lower_{tag}"; paw=f"hind_paw_{tag}"
            path=[
                (-1.18,1.075,side*0.275,0.225),
                (-1.17,0.76,side*0.300,0.192),
                (-1.30,0.52,side*0.325,0.142),
                (-1.39,0.365,side*0.345,0.102),
                (-1.29,0.195,side*0.355,0.068)]
            paw_center=(-1.27,0.115,side*0.36); paw_radii=(0.175,0.085,0.112)

        limb_specs.append((kind,side,parent,upper,lower,paw,path,paw_center,paw_radii))
        limb_field=np.full(X.shape,1e3,dtype=np.float32)
        for pa,pb in zip(path[:-1],path[1:]):
            a=np.asarray(pa[:3],dtype=np.float32); b=np.asarray(pb[:3],dtype=np.float32)
            ab=b-a; denom=float(np.dot(ab,ab))
            t=np.clip(((X-a[0])*ab[0]+(Y-a[1])*ab[1]+(Z-a[2])*ab[2])/max(denom,1e-8),0.0,1.0)
            qx=a[0]+t*ab[0]; qy=a[1]+t*ab[1]; qz=a[2]+t*ab[2]
            radius=pa[3]+(pb[3]-pa[3])*t
            segment_sdf=np.sqrt((X-qx)**2+(Y-qy)**2+(Z-qz)**2)-radius
            limb_field=smooth_min(limb_field,segment_sdf,0.055)

        px,py,pz=paw_center; rx,ryp,rzp=paw_radii
        paw_sdf=(np.sqrt(((X-px)/rx)**2+((Y-py)/ryp)**2+((Z-pz)/rzp)**2)-1.0)*min(rx,ryp,rzp)
        limb_field=smooth_min(limb_field,paw_sdf,0.075)
        field=smooth_min(field,limb_field,0.13)

    # A single scalar field guarantees there are no independently moving limb shells.
    from scipy.ndimage import label as connected_label
    component_count=connected_label(field<0.0)[1]
    if component_count != 1:
        raise RuntimeError(f"Connected body/leg volume should be one component; found {component_count}.")

    vertices,faces,normals,_=marching_cubes(
        field.astype(np.float32),level=0.0,spacing=(step,step,step),
        gradient_direction="ascent",allow_degenerate=False)
    vertices += np.asarray([xs[0],ys[0],zs[0]],dtype=np.float32)
    uv=np.column_stack(((vertices[:,0]-xs[0])/(xs[-1]-xs[0]),
                        (vertices[:,2]-zs[0])/(zs[-1]-zs[0]))).astype(np.float32)

    def point_path_distance(point,path):
        best=1e6
        for pa,pb in zip(path[:-1],path[1:]):
            a=np.asarray(pa[:3],dtype=float); b=np.asarray(pb[:3],dtype=float)
            ab=b-a; denom=float(np.dot(ab,ab))
            t=float(np.clip(np.dot(point-a,ab)/max(denom,1e-8),0.0,1.0))
            distance=float(np.linalg.norm(point-(a+t*ab)))
            best=min(best,distance)
        return best

    def connected_skin_weights(point):
        base=blend_x_weights(float(point[0]),AXIAL)
        best_score=0.0
        best_local=None
        y=float(point[1])
        for kind,side,parent,upper,lower,paw,path,paw_center,paw_radii in limb_specs:
            distance=point_path_distance(point,path)
            score=0.97*math.exp(-((distance/0.32)**4))
            if score<=best_score:
                continue

            def smoothstep(value):
                value=float(np.clip(value,0.0,1.0))
                return value*value*(3.0-2.0*value)

            if y>=0.56:
                attach=smoothstep((0.98-y)/0.42)
                local=[(parent,1.0-attach),(upper,attach)]
            elif y>=0.27:
                bend=smoothstep((0.56-y)/0.22)
                local=[(upper,1.0-bend),(lower,bend)]
            else:
                paw_blend=smoothstep((0.29-y)/0.14)
                local=[(lower,1.0-paw_blend),(paw,paw_blend)]
            best_score=score
            best_local=local

        if best_local is None:
            return base
        result=[(bone,weight*(1.0-best_score)) for bone,weight in base]
        result.extend((bone,weight*best_score) for bone,weight in best_local)
        return result

    # Tan stockings and paws are material regions on the same continuous surface.
    centroids=vertices[faces].mean(axis=1)
    nearest=np.full(len(centroids),1e6,dtype=np.float32)
    for spec in limb_specs:
        distances=np.asarray([point_path_distance(p,spec[6]) for p in centroids],dtype=np.float32)
        nearest=np.minimum(nearest,distances)
    tan_mask=(centroids[:,1]<0.405)&(nearest<0.205)
    black_faces=faces[~tan_mask]
    tan_faces=faces[tan_mask]
    if len(black_faces):
        add_mesh("Smooth black coat",vertices,normals,uv,black_faces,connected_skin_weights)
    if len(tan_faces):
        add_mesh("Warm tan markings",vertices,normals,uv,tan_faces,connected_skin_weights)

    print(f"Unified body/legs: 1 connected volume, {len(vertices):,} vertices, {len(faces):,} triangles; tan faces {len(tan_faces):,}")

build_connected_body_and_legs()''', "connected torso and legs")

replace_once(
'''# Each leg is built from two overlapping, independently weighted segments plus
# a paw. The elbow/hock cap overlaps both segments so no seam opens during bends.
for kind,side in [("front",1),("front",-1),("hind",1),("hind",-1)]:''',
'''# Separate leg shells are disabled; all four limbs are part of the unified SDF surface.
for kind,side in []:''', "remove separate limb surfaces")

replace_once(
'''CLIPS={"Standing":(6.4,pose_idle),"Walking":(5.4,pose_walk),"Sitting":(3.2,pose_sit),"Sleeping":(6.0,pose_sleep),"Sniffing":(3.2,pose_sniff),"MouseReaction":(2.4,pose_reaction),"Grooming":(4.0,pose_groom),"Tracking":(4.8,pose_track),"Digging":(2.4,pose_dig),"Stretching":(3.2,pose_stretch),"ShakeOff":(1.8,pose_shake),"EarScratch":(3.0,pose_ear_scratch)}''',
'''def pose_pee(t):
    a={b[0]:0.0 for b in BONES}
    # Balanced male-dog-style hind-leg lift; the opposite paw remains planted.
    a['spine_rear']=-2.0
    a['spine_mid']=1.5
    a['chest']=1.0
    a['neck']=-4.0+1.0*math.sin(t*1.8)
    a['head']=-3.0
    a['hind_upper_near']=-38.0
    a['hind_lower_near']=72.0
    a['hind_paw_near']=-27.0
    a['hind_upper_far']=3.0
    a['hind_lower_far']=-4.0
    a['hind_paw_far']=1.0
    a['front_upper_near']=-2.0
    a['front_upper_far']=-2.0
    a['tail_1']=18.0+1.5*math.sin(t*2.7)
    a['tail_2']=15.0+2.0*math.sin(t*2.7+0.3)
    a['tail_3']=12.0+2.5*math.sin(t*2.7+0.6)
    return a,0.0

def pose_poop(t):
    a={b[0]:0.0 for b in BONES}
    # Low, stable squat: rear legs fold, spine rounds gently and tail lifts.
    a['spine_rear']=-7.0+1.0*math.sin(t*2.0)
    a['spine_mid']=12.0+1.0*math.sin(t*2.0+0.3)
    a['chest']=-5.0
    a['neck']=-17.0+1.5*math.sin(t*2.2)
    a['head']=-10.0+1.5*math.sin(t*2.6)
    a['front_upper_near']=-5.0
    a['front_upper_far']=-5.0
    a['front_lower_near']=8.0
    a['front_lower_far']=8.0
    a['hind_upper_near']=24.0
    a['hind_upper_far']=24.0
    a['hind_lower_near']=-48.0
    a['hind_lower_far']=-48.0
    a['hind_paw_near']=18.0
    a['hind_paw_far']=18.0
    a['tail_1']=19.0
    a['tail_2']=17.0
    a['tail_3']=14.0
    return a,-0.075

def pose_lick_monitor(t):
    a={b[0]:0.0 for b in BONES}
    # Reach the muzzle toward the glass and extend the tongue in short flicks.
    a['neck']=-14.0+1.5*math.sin(t*2.0)
    a['head']=-20.0+2.5*math.sin(t*8.5)
    a['spine_mid']=2.0
    a['chest']=-4.0
    a['ear_near']=3.0*math.sin(t*3.0)
    a['ear_far']=-3.0*math.sin(t*3.0)
    a['tail_1']=4.0
    a['tail_2']=7.0+2.0*math.sin(t*3.5)
    a['tail_3']=9.0+3.0*math.sin(t*3.5+0.4)
    a['tongue']=12.0+18.0*max(0.0,math.sin(t*8.5))
    return a,-0.02

CLIPS={"Standing":(6.4,pose_idle),"Walking":(5.4,pose_walk),"Sitting":(3.2,pose_sit),"Sleeping":(6.0,pose_sleep),"Sniffing":(3.2,pose_sniff),"MouseReaction":(2.4,pose_reaction),"Grooming":(4.0,pose_groom),"LickingMonitor":(3.6,pose_lick_monitor),"Tracking":(4.8,pose_track),"Digging":(2.4,pose_dig),"Stretching":(3.2,pose_stretch),"ShakeOff":(1.8,pose_shake),"EarScratch":(3.0,pose_ear_scratch),"Pee":(4.8,pose_pee),"Poop":(5.2,pose_poop)}''', "monitor licking animation")

path.write_text(source, encoding="utf-8")
print("Patched", path, "with", len(source.splitlines()), "lines")
