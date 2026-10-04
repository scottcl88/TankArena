"""Adapt Godot's --no-hash flag to the standard Python catalog compiler.

CPython emits MO files without a hash table, so this option is already satisfied.
The upstream compiler and PSF license are verified isolated build inputs.
"""
import os
import runpy
import sys

source = os.environ["TANKARENA_MSGFMT_SOURCE"]
arguments = [arg for arg in sys.argv[1:] if arg != "--no-hash"]
# Godot puts -o after the input; CPython's getopt expects options first.
if "-o" in arguments:
    index = arguments.index("-o")
    output = arguments[index : index + 2]
    del arguments[index : index + 2]
    arguments = output + arguments
sys.argv = [source] + arguments
runpy.run_path(source, run_name="__main__")
