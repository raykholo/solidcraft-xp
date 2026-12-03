"""Window-only CI captures, adapted from SolidCraft 2000 (MIT)."""
import ctypes
from ctypes import wintypes
import time
from PIL import Image, ImageDraw, ImageGrab, ImageChops
import struct
user32 = ctypes.windll.user32
# Declare pointer-sized handles explicitly: CI runs 64-bit Python.
gdi32 = ctypes.windll.gdi32
CALLBACK = ctypes.WINFUNCTYPE(wintypes.BOOL, wintypes.HWND, wintypes.LPARAM)
for dll, name, args, result in [
    (user32, "EnumWindows", [CALLBACK, wintypes.LPARAM], wintypes.BOOL),
    (user32, "EnumChildWindows", [wintypes.HWND, CALLBACK, wintypes.LPARAM], wintypes.BOOL),
    (user32, "IsWindowVisible", [wintypes.HWND], wintypes.BOOL),
    (user32, "IsWindowEnabled", [wintypes.HWND], wintypes.BOOL),
    (user32, "GetClassNameW", [wintypes.HWND, wintypes.LPWSTR, ctypes.c_int], ctypes.c_int),
    (user32, "GetWindowTextW", [wintypes.HWND, wintypes.LPWSTR, ctypes.c_int], ctypes.c_int),
    (user32, "GetWindowRect", [wintypes.HWND, ctypes.POINTER(wintypes.RECT)], wintypes.BOOL),
    (user32, "GetDC", [wintypes.HWND], wintypes.HDC),
    (user32, "ReleaseDC", [wintypes.HWND, wintypes.HDC], ctypes.c_int),
    (user32, "PrintWindow", [wintypes.HWND, wintypes.HDC, wintypes.UINT], wintypes.BOOL),
    (user32, "PostMessageW", [wintypes.HWND, wintypes.UINT, wintypes.WPARAM, wintypes.LPARAM], wintypes.BOOL),
    (user32, "SendMessageW", [wintypes.HWND, wintypes.UINT, wintypes.WPARAM, wintypes.LPARAM], wintypes.LPARAM),
    (gdi32, "CreateCompatibleDC", [wintypes.HDC], wintypes.HDC),
    (gdi32, "CreateCompatibleBitmap", [wintypes.HDC, ctypes.c_int, ctypes.c_int], wintypes.HBITMAP),
    (gdi32, "SelectObject", [wintypes.HDC, wintypes.HANDLE], wintypes.HANDLE),
    (gdi32, "DeleteObject", [wintypes.HANDLE], wintypes.BOOL),
    (gdi32, "DeleteDC", [wintypes.HDC], wintypes.BOOL),
    (gdi32, "GetDIBits", [wintypes.HDC, wintypes.HBITMAP, wintypes.UINT, wintypes.UINT,
                          ctypes.c_void_p, ctypes.c_void_p, wintypes.UINT], ctypes.c_int),
]:
    fn = getattr(dll, name)
    fn.argtypes, fn.restype = args, result
user32.SetProcessDPIAware()


def windows(parent=None):
    found = []

    @CALLBACK
    def collect(hwnd, unused):
        found.append(hwnd)
        return True

    if parent is None:
        user32.EnumWindows(collect, 0)
    else:
        user32.EnumChildWindows(parent, collect, 0)
    return found


def caption(hwnd, class_name=False):
    buf = ctypes.create_unicode_buffer(2048)
    fn = user32.GetClassNameW if class_name else user32.GetWindowTextW
    fn(hwnd, buf, len(buf))
    return buf.value.replace("&", "")


def wizard():
    for hwnd in windows():
        rect = wintypes.RECT()
        user32.GetWindowRect(hwnd, ctypes.byref(rect))
        if (caption(hwnd, True) == "TWizardForm" and user32.IsWindowVisible(hwnd)
                and rect.right > rect.left and rect.bottom > rect.top):
            return hwnd
    return None


def wait_for(predicate, description, timeout=60):
    until = time.monotonic() + timeout
    while time.monotonic() < until:
        value = predicate()
        if value:
            return value
        time.sleep(0.1)
    raise RuntimeError("Timed out waiting for " + description)


def control(text):
    hwnd = wizard()
    return next((child for child in windows(hwnd) if user32.IsWindowVisible(child)
                 and caption(child) == text), None) if hwnd else None


def page(text, timeout=60):
    wait_for(lambda: control(text), text, timeout)


def click(text):
    child = wait_for(lambda: (h if (h := control(text)) and user32.IsWindowEnabled(h)
                             else None), "enabled " + text)
    # Post the click so Install can keep processing while we capture progress.
    if not user32.PostMessageW(child, 0x00F5, 0, 0):  # BM_CLICK
        raise ctypes.WinError()


# A skinned window's rectangular bounds include transparent rounded corners.
# Mask those pixels as well as providing a fresh, flat outer margin.
user32.GetWindowRgn.argtypes = [wintypes.HWND, wintypes.HANDLE]
user32.GetWindowRgn.restype = ctypes.c_int
gdi32.CreateRectRgn.argtypes = [ctypes.c_int] * 4
gdi32.CreateRectRgn.restype = wintypes.HANDLE
gdi32.GetRegionData.argtypes = [wintypes.HANDLE, wintypes.DWORD, ctypes.c_void_p]
gdi32.GetRegionData.restype = wintypes.DWORD


def window_mask(window, hwnd):
    region = gdi32.CreateRectRgn(0, 0, 0, 0)
    mask = None
    try:
        if user32.GetWindowRgn(hwnd, region):
            size = gdi32.GetRegionData(region, 0, None)
            if not size:
                raise ctypes.WinError()
            data = ctypes.create_string_buffer(size)
            if not gdi32.GetRegionData(region, size, data):
                raise ctypes.WinError()
            header_size, _, count = struct.unpack_from("<III", data.raw)
            mask = Image.new("L", window.size, 0)
            draw = ImageDraw.Draw(mask)
            for i in range(count):
                left, top, right, bottom = struct.unpack_from(
                    "<iiii", data.raw, header_size + i * 16)
                if right > left and bottom > top:
                    draw.rectangle((left, top, right - 1, bottom - 1), fill=255)
    finally:
        gdi32.DeleteObject(region)
    return mask


def framed_window(window, hwnd, companions=False):
    canvas = Image.new("RGB", (window.width + 32, window.height + 32), "#3A6EA5")
    mask = window_mask(window, hwnd)
    canvas.paste(window, (16, 16), mask)
    if companions:
        bounds = wintypes.RECT()
        if not user32.GetWindowRect(hwnd, ctypes.byref(bounds)):
            raise ctypes.WinError()
        process = wintypes.DWORD()
        user32.GetWindowThreadProcessId(hwnd, ctypes.byref(process))
        # EnumWindows enumerates top to bottom. Replay the other surfaces in
        # reverse order, clipping to the main rectangle to keep its flat frame.
        for other in reversed(process_windows(process.value)):
            if other == hwnd:
                continue
            rect = wintypes.RECT()
            if not user32.GetWindowRect(other, ctypes.byref(rect)):
                raise ctypes.WinError()
            left, top = max(bounds.left, rect.left), max(bounds.top, rect.top)
            right, bottom = min(bounds.right, rect.right), min(bounds.bottom, rect.bottom)
            if right <= left or bottom <= top:
                continue
            overlay = render_window(other, transparency=True)
            region = window_mask(overlay, other)
            if region is not None:
                overlay.putalpha(ImageChops.multiply(overlay.getchannel("A"), region))
            overlay = overlay.crop((left - rect.left, top - rect.top,
                                    right - rect.left, bottom - rect.top))
            canvas.paste(overlay, (16 + left - bounds.left, 16 + top - bounds.top), overlay)
    return canvas


def shot(out, name, hwnd=None, companions=False):
    # Desktop images are diagnostics only. Named release captures always render
    # the requested HWND plus optional process companions, never desktop pixels.
    ImageGrab.grab().save(out / f"screen-{name}.png")
    if hwnd is not None:
        canvas = framed_window(render_window(hwnd), hwnd, companions)
        canvas.save(out / f"{name}.png")
    print(f"screenshot {name if hwnd else 'screen-' + name}.png", flush=True)


def process_windows(pid):
    found = []
    for hwnd in windows():
        process = wintypes.DWORD()
        user32.GetWindowThreadProcessId(hwnd, ctypes.byref(process))
        rect = wintypes.RECT()
        user32.GetWindowRect(hwnd, ctypes.byref(rect))
        if (process.value == pid and user32.IsWindowVisible(hwnd)
                and rect.right > rect.left and rect.bottom > rect.top):
            found.append(hwnd)
    return found

user32.GetWindowThreadProcessId.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.DWORD)]
user32.SetWindowPos.argtypes = [wintypes.HWND, wintypes.HWND, ctypes.c_int,
                               ctypes.c_int, ctypes.c_int, ctypes.c_int, wintypes.UINT]
user32.ShowWindow.argtypes = [wintypes.HWND, ctypes.c_int]
user32.SetForegroundWindow.argtypes = [wintypes.HWND]
user32.SetWindowTextW.argtypes = [wintypes.HWND, wintypes.LPCWSTR]
user32.SetWindowTextW.restype = wintypes.BOOL


user32.GetWindowLongW.argtypes = [wintypes.HWND, ctypes.c_int]
user32.GetWindowLongW.restype = wintypes.LONG
user32.GetLayeredWindowAttributes.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.DWORD),
                                            ctypes.POINTER(wintypes.BYTE), ctypes.POINTER(wintypes.DWORD)]
user32.GetLayeredWindowAttributes.restype = wintypes.BOOL
gdi32.CreateDIBSection.argtypes = [wintypes.HDC, ctypes.c_void_p, wintypes.UINT,
                                   ctypes.POINTER(ctypes.c_void_p), wintypes.HANDLE, wintypes.DWORD]
gdi32.CreateDIBSection.restype = wintypes.HBITMAP
gdi32.GdiFlush.argtypes = []
gdi32.GdiFlush.restype = wintypes.BOOL
gdi32.PatBlt.argtypes = [wintypes.HDC, ctypes.c_int, ctypes.c_int, ctypes.c_int,
                        ctypes.c_int, wintypes.DWORD]
gdi32.PatBlt.restype = wintypes.BOOL


def render_window(hwnd, transparency=False):
    rect = wintypes.RECT()
    if not user32.GetWindowRect(hwnd, ctypes.byref(rect)):
        raise ctypes.WinError()
    width, height = rect.right - rect.left, rect.bottom - rect.top
    dc = user32.GetDC(hwnd)
    mem = gdi32.CreateCompatibleDC(dc)
    # A 32-bit DIB is essential: a display-compatible bitmap may discard alpha.
    info = ctypes.create_string_buffer(struct.pack(
        "<IiiHHIIiiII", 40, width, -height, 1, 32, 0, 0, 0, 0, 0, 0))
    bits = ctypes.c_void_p()
    bitmap = gdi32.CreateDIBSection(dc, info, 0, ctypes.byref(bits), None, 0)
    old = gdi32.SelectObject(mem, bitmap)
    try:
        if not gdi32.PatBlt(mem, 0, 0, width, height, 0x00000042):  # BLACKNESS
            raise ctypes.WinError()
        if not user32.PrintWindow(hwnd, mem, 2):  # PW_RENDERFULLCONTENT
            raise ctypes.WinError()
        gdi32.SelectObject(mem, old)
        gdi32.GdiFlush()
        pixels = ctypes.string_at(bits, width * height * 4)
        window = Image.frombytes("RGB", (width, height), pixels, "raw", "BGRX")
        if not transparency:
            return window
        window = window.convert("RGBA")
        if user32.GetWindowLongW(hwnd, -20) & 0x80000:  # WS_EX_LAYERED
            key, alpha, flags = wintypes.DWORD(), wintypes.BYTE(), wintypes.DWORD()
            if user32.GetLayeredWindowAttributes(hwnd, ctypes.byref(key),
                                                 ctypes.byref(alpha), ctypes.byref(flags)):
                # WinForms TransparencyKey balloons use LWA_COLORKEY, not
                # UpdateLayeredWindow's per-pixel alpha surface.
                rgb = (key.value & 255, (key.value >> 8) & 255, (key.value >> 16) & 255)
                opacity = alpha.value if flags.value & 2 else 255
                window.putdata([(*pixel[:3], 0 if flags.value & 1 and pixel[:3] == rgb else opacity)
                                for pixel in window.getdata()])
            else:
                # UpdateLayeredWindow surfaces contain premultiplied BGRA.
                # The app supplies its own bitmap when WM_PRINT is requested.
                window = Image.frombytes("RGBa", (width, height), pixels,
                                         "raw", "BGRa").convert("RGBA")
                if window.getchannel("A").getextrema()[1] == 0:
                    raise RuntimeError("Layered window did not supply an alpha bitmap")
        return window
    finally:
        gdi32.SelectObject(mem, old)
        gdi32.DeleteObject(bitmap)
        gdi32.DeleteDC(mem)
        user32.ReleaseDC(hwnd, dc)
