from PIL import Image
import os

src = r"G:\unity_project\RestaurantVirtualTraining\Assets\Art\Textures\Kitchen\ChickenBrothMachine\ChickenBroth_MetallicRoughness_4K.png"
dst = r"G:\unity_project\RestaurantVirtualTraining\Assets\Art\Textures\Kitchen\ChickenBrothMachine\ChickenBroth_URP_MetallicMap_4K.png"

im = Image.open(src).convert("RGBA")
_r, g, b, _a = im.split()
# Unity MetallicSmoothness: R=Metallic (glTF B), G=AO=255, B=0, A=Smoothness=255-Roughness(G)
out = Image.merge(
    "RGBA",
    (
        b,
        Image.new("L", im.size, 255),
        Image.new("L", im.size, 0),
        Image.eval(g, lambda v: 255 - v),
    ),
)
out.save(dst, optimize=True)
print("wrote", dst, "size", out.size, "bytes", os.path.getsize(dst))
