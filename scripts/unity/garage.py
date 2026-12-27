# Writes the list of boxes the menus' garage is built from (Runtime/Resources/RL_Garage.txt, read by RLStudio.cs): python3 garage.py <that file>
import sys, math
L=["# The team's garage behind the car in the menus (RLStudio.cs), written by scripts/unity/garage.py. A box: middle x y z, size x y z, colour (hex, or paint / trim / stripe: the team's), shine 0-1, glow. The car stands at 0,0 and the camera looks along +z."]
def box(x,y,z,sx,sy,sz,c,sh=0.3,gl=0): L.append(f"{x:g} {y:g} {z:g} {sx:g} {sy:g} {sz:g} {c} {sh:g} {gl:g}")
Z=5.6
box(0,2.6,Z+0.25,30,5.2,0.2,"0E1013",.2)
# dark wall panels with thin upright lights between them
for k in range(-6,7):
    x=k*2.05
    if abs(k)>0: box(x,1.5,Z+0.06,1.9,2.4,0.1,"2A2E35",.62); box(x,0.86,Z+0.0,1.9,0.02,0.02,"14161A",.4)
    if k<6: box(x+1.025,1.5,Z+0.08,0.045,2.4,0.04,"DDE8FF" ,.2,2.4)
# the team's band along the top, lit from under
box(0,3.02,Z,27,0.6,0.14,"paint",.6,0); box(0,2.7,Z-0.02,27,0.03,0.14,"stripe",.5,1.1); box(0,3.34,Z-0.01,27,0.05,0.14,"trim",.5)
box(0,0.15,Z-0.02,27,0.3,0.14,"0A0B0D",.5)
# the way through to the back
box(0,1.42,Z+0.0,1.9,2.55,0.1,"07080A",.3); box(0,2.68,Z-0.05,1.98,0.05,0.12,"paint",.5)
for s in(-1,1):
    box(s*0.97,1.42,Z-0.05,0.05,2.55,0.12,"paint",.5)
    for i,x in enumerate((2.55,3.85,5.15,7.6)):
        box(s*x,0.5,Z-0.55,1.22,0.9,0.75,"paint" if i==1 else "181B20",.6); box(s*x,0.97,Z-0.55,1.26,0.04,0.8,"5B626C",.8)
        for k in range(4): box(s*x,0.2+k*0.2,Z-0.93,1.1,0.014,0.012,"08090B",.3)
        for k in range(4): box(s*x,0.255+k*0.2,Z-0.935,0.3,0.018,0.014,"8E959E",.8)
    # timing screens: thin traces on black, in pairs
    for i,x in enumerate((2.3,3.2,4.75,5.65)):
        box(s*x,1.72,Z-0.32,0.84,0.5,0.05,"050608",.8)
        col=("F2C230","5AC8FA","6EE08A","FF6B57")
        for t in range(3):
            y0=1.88-t*0.14
            for k in range(14): box(s*x-0.36+k*0.055,y0+0.035*math.sin(k*(0.7+0.3*t)+i*1.7+t),Z-0.35,0.05,0.008,0.004,col[(t+i)%4],.2,1.5)
        box(s*x-0.3,1.945,Z-0.35,0.16,0.014,0.004,"FFFFFF",.2,1.2)
    for i in range(3):
        for k in range(4): L.append(f"tyre {s*(9.2+i*0.8):g} {0.2+k*0.39:g} {Z-1.0-i*0.3:g} 0.36 0.36 {'paint' if k==3 else '101215'}")
    box(s*3.1,3.9,-0.6,0.09,0.09,11,"22262C",.6)
# rows of lights on the frame overhead
for z in (-3.4,-0.6,2.2,4.2):
    box(0,3.94,z,7.6,0.07,0.07,"22262C",.6)
    for s in(-1,1): box(s*1.5,3.86,z,2.5,0.05,0.16,"F4F8FF",.2,3.4)
for s in(-1,1): box(s*1.35,0.004,0,0.06,0.006,6.3,"paint",.5)
for z in(-3.15,3.15): box(0,0.004,z,2.76,0.006,0.06,"paint",.5)
open(sys.argv[1],'w').write("\n".join(L)+"\n"); print(len(L),"parts")
