#!/usr/bin/env python3
"""Bake the desk's authored wear mask; no runtime generation or random updates.
R: exposed wood scratches, G: dark cuts/stains, B: rubbed varnish.
Requires Pillow. Coordinates are metres in the station's world X/Z plane.
"""
from pathlib import Path
import math
import random
from PIL import Image, ImageDraw, ImageFilter

rng = random.Random(7129)
W, H, AA = 2048, 1024, 2
size = W * AA, H * AA
channels = [Image.new('L', size) for _ in range(3)]
draws = [ImageDraw.Draw(im) for im in channels]

def pt(x, z):
    # PNG top becomes UV v=1 in Unity.
    return ((x + 2.3) / 4.6 * size[0], (1 - (z - .2) / 1.8) * size[1])

def stroke(channel, points, width, value):
    draws[channel].line([pt(x, z) for x, z in points], fill=value,
                        width=max(1, round(width / 4.6 * size[0])), joint='curve')

# Uneven areas rubbed by sleeves and by objects being dragged across the desk.
patches = Image.new('L', size)
pd = ImageDraw.Draw(patches)
for x, z, rx, rz in [(-1.62,.48,.31,.11),(-.59,.37,.28,.09),(.05,.29,.39,.055),
                       (1.28,.47,.23,.14),(1.94,.74,.16,.24),(-1.8,1.12,.17,.12),
                       (.34,1.36,.27,.12),(-.24,.57,.16,.10)]:
    for _ in range(13):
        cx, cz = x+rng.gauss(0,rx*.36), z+rng.gauss(0,rz*.36)
        sx, sz = rx*rng.uniform(.25,.65), rz*rng.uniform(.3,.7)
        a,b=pt(cx-sx,cz+sz),pt(cx+sx,cz-sz)
        pd.ellipse([a,b],fill=rng.randint(40,135))
channels[2]=patches.filter(ImageFilter.GaussianBlur(13*AA))
draws[2]=ImageDraw.Draw(channels[2])

# Local overlapping scratches, rather than one stroke in each regular cell.
for cx, cz, count, spread in [(-1.65,.49,19,.14),(-.60,.40,14,.11),(1.28,.45,15,.16),
                              (1.91,.96,9,.13),(-1.83,1.31,7,.09),(.01,1.15,5,.12)]:
    base_angle=rng.uniform(-.45,.65)
    for _ in range(count):
        x,z=cx+rng.gauss(0,spread),cz+rng.gauss(0,spread*.38)
        length=rng.uniform(.022,.17)
        angle=base_angle+rng.gauss(0,.24)
        dx,dz=math.cos(angle)*length,math.sin(angle)*length
        points=[(x-dx/2,z-dz/2),(x+rng.uniform(-.015,.015),z+rng.uniform(-.003,.003)),(x+dx/2,z+dz/2)]
        stroke(0,points,rng.uniform(.0005,.0018),rng.randint(75,205))
        if rng.random()<.24:
            stroke(1,[(px,pz+.0018) for px,pz in points],.001,rng.randint(45,115))

# A few unrelated marks; deliberately different lengths, angles and depths.
for _ in range(29):
    x,z=rng.uniform(-2.1,2.12),rng.uniform(.34,1.79)
    angle=rng.uniform(-math.pi,math.pi)
    length=rng.uniform(.012,.085)
    stroke(rng.choice([0,1]),[(x,z),(x+math.cos(angle)*length,z+math.sin(angle)*length)],
           rng.uniform(.0007,.002),rng.randint(45,150))

# Small irregular chips, concentrated on parts of the front edge, with gaps.
for lo,hi in [(-2.1,-1.66),(-1.27,-.75),(-.21,.19),(.81,1.04),(1.62,2.12)]:
    for _ in range(15):
        x=rng.uniform(lo,hi); z=rng.choice([.203,.276,.321])+rng.uniform(-.001,.003)
        length=rng.uniform(.005,.035)
        stroke(0,[(x,z),(x+length*.4,z+rng.uniform(.001,.004)),(x+length,z)],
               rng.uniform(.001,.004),rng.randint(80,220))

# A broken tea-cup ring, off-centre from the current mug position.
cx,cz=-.52,.45
for start,end in [(8,71),(82,153),(172,246),(254,343)]:
    points=[]
    for degrees in range(start,end+1,2):
        a=math.radians(degrees);r=.082+math.sin(a*7)*.0014+rng.uniform(-.0008,.0008)
        points.append((cx+math.cos(a)*r,cz+math.sin(a)*r))
    stroke(1,points,.0024,rng.randint(80,120))

mask=Image.merge('RGB',tuple(c.resize((W,H),Image.Resampling.LANCZOS) for c in channels))
target=Path(__file__).resolve().parents[1]/'Assets/_Game/Resources/Textures/DesktopWear.png'
mask.save(target,optimize=True)
print(target)
