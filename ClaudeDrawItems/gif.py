from PIL import Image
BG = (162, 204, 130)
def gif(frames, path, S=3, ms=125):
    ims = []
    for f in frames:
        im = Image.new('RGB', (96 * S, 96 * S), BG)
        fi = Image.fromarray(f).resize((96 * S, 96 * S), Image.NEAREST)
        im.paste(fi, (0, 0), fi)
        ims.append(im.convert('P', palette=Image.ADAPTIVE, colors=255))
    ims[0].save(path, save_all=True, append_images=ims[1:], duration=ms, loop=0, disposal=2)
    return path
