# The DMG's window, read by dmgbuild: Jumpscare, an arrow, and Applications.
# Without hide_extensions, which tags the app and breaks its signature.
files = [".build/Jumpscare.app"]
symlinks = {"Applications": "/Applications"}
icon = ".build/AppIcon.icns"
background = ".build/background.png"  # dmgbuild adds background@2x.png by itself
window_rect = ((200, 200), (640, 428))  # the title bar takes 28 of the height
icon_size = 128
text_size = 14
icon_locations = {"Jumpscare.app": (160, 170), "Applications": (480, 170)}
