import sys; sys.path.insert(0,'/Volumes/D/TEST/co-lau-loan-the/design/map-art')
from kitbash import grab, Image, load_bin, MAPS
b,ts,rows,cols=load_bin(MAPS/'M13.bin'); print('M13 ts',ts,rows,cols)
items={'tree_a':grab('M13',1,5,0,2),'tree_b':grab('M13',0,4,21,25),'tree_c':grab('M13',1,6,31,35),
       'temple':grab('M10',5,7,68,72)}
# island including ground tiles: grab ignores non-empty types, so do raw
from kitbash import sheet, CELL
def raw(mid,r0,r1,c0,c1):
    b,ts,rows,cols=load_bin(MAPS/f'{mid}.bin'); sh=sheet(ts); per=sh.width//CELL
    im=Image.new('RGBA',((c1-c0+1)*CELL,(r1-r0+1)*CELL))
    for r in range(r0,r1+1):
        for c in range(c0,c1+1):
            t=b[15+r*cols+c]
            if t: i=t-1; im.alpha_composite(sh.crop(((i%per)*CELL,(i//per)*CELL,(i%per+1)*CELL,(i//per+1)*CELL)),((c-c0)*CELL,(r-r0)*CELL))
    return im
items['island']=raw('M13',3,7,7,13)
for k,v in items.items(): v.save(k+'.png'); print(k,v.size)
