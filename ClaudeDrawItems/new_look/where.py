"""where everything is: the scripts work in this folder, whatever PC it's on"""
import os
HERE = os.path.dirname(os.path.abspath(__file__)).replace('\\', '/')
GEN = os.path.dirname(HERE)                                  # ClaudeDrawItems
APP = os.path.dirname(GEN) + '/src/App/Assets/'
BASE = HERE + '/base/'                                       # ronda_anim.json and sounds.json at 16 fps, before the doubling
