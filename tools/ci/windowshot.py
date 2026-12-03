"""Window-only CI captures, adapted from SolidCraft 2000 (MIT)."""
import ctypes
from ctypes import wintypes
import time
from PIL import Image, ImageDraw, ImageGrab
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


def framed_window(window, hwnd):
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
    canvas = Image.new("RGB", (window.width + 32, window.height + 32), "#3A6EA5")
    canvas.paste(window, (16, 16), mask)
    return canvas


def shot(out, name, hwnd=None, overlays=(), screen_region=False):
    screen_name = "screen-" + name
    ImageGrab.grab().save(out / f"{screen_name}.png")
    if hwnd is not None:
        rect = wintypes.RECT()
        if not user32.GetWindowRect(hwnd, ctypes.byref(rect)):
            raise ctypes.WinError()
        width, height = rect.right - rect.left, rect.bottom - rect.top
        if screen_region:
            # Capture the desktop compositor, including per-pixel alpha windows
            # and notification forms which PrintWindow cannot reproduce.
            owner_pid = wintypes.DWORD()
            user32.GetWindowThreadProcessId(hwnd, ctypes.byref(owner_pid))
            # Refuse a contaminated capture if another topmost application
            # covers any of the requested region. EnumWindows is in Z order.
            for other in windows():
                if other == hwnd:
                    break
                if not user32.IsWindowVisible(other):
                    continue
                other_pid = wintypes.DWORD()
                user32.GetWindowThreadProcessId(other, ctypes.byref(other_pid))
                bounds = wintypes.RECT()
                user32.GetWindowRect(other, ctypes.byref(bounds))
                if (other_pid.value != owner_pid.value
                        and max(rect.left, bounds.left) < min(rect.right, bounds.right)
                        and max(rect.top, bounds.top) < min(rect.bottom, bounds.bottom)):
                    raise RuntimeError("Another application overlaps screenshot " + name)
            window = ImageGrab.grab(bbox=(rect.left, rect.top, rect.right, rect.bottom))
            canvas = framed_window(window, hwnd)
            canvas.save(out / f"{name}.png")
            print(f"screenshot {name}.png", flush=True)
            return
        dc = user32.GetDC(hwnd)
        mem = gdi32.CreateCompatibleDC(dc)
        bitmap = gdi32.CreateCompatibleBitmap(dc, width, height)
        old = gdi32.SelectObject(mem, bitmap)
        try:
            if not user32.PrintWindow(hwnd, mem, 2):  # PW_RENDERFULLCONTENT
                raise ctypes.WinError()
            gdi32.SelectObject(mem, old)
            # BITMAPINFOHEADER: top-down, 32-bit uncompressed BGRX pixels.
            import struct
            info = ctypes.create_string_buffer(struct.pack(
                "<IiiHHIIiiII", 40, width, -height, 1, 32, 0, 0, 0, 0, 0, 0))
            pixels = ctypes.create_string_buffer(width * height * 4)
            if gdi32.GetDIBits(mem, bitmap, 0, height, pixels, info, 0) != height:
                raise ctypes.WinError()
            window = Image.frombytes("RGB", (width, height), pixels.raw, "raw", "BGRX")
            for overlay in reversed(overlays):
                if overlay == hwnd:
                    continue
                bounds = wintypes.RECT()
                user32.GetWindowRect(overlay, ctypes.byref(bounds))
                image = render_window(overlay)
                window.paste(image, (bounds.left - rect.left,
                                     bounds.top - rect.top))
            canvas = framed_window(window, hwnd)
            canvas.save(out / f"{name}.png")
        finally:
            gdi32.SelectObject(mem, old)
            gdi32.DeleteObject(bitmap)
            gdi32.DeleteDC(mem)
            user32.ReleaseDC(hwnd, dc)
    print(f"screenshot {name if hwnd else screen_name}.png", flush=True)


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


def render_window(hwnd):
    rect = wintypes.RECT()
    if not user32.GetWindowRect(hwnd, ctypes.byref(rect)):
        raise ctypes.WinError()
    width, height = rect.right - rect.left, rect.bottom - rect.top
    dc = user32.GetDC(hwnd)
    mem = gdi32.CreateCompatibleDC(dc)
    bitmap = gdi32.CreateCompatibleBitmap(dc, width, height)
    old = gdi32.SelectObject(mem, bitmap)
    try:
        if not user32.PrintWindow(hwnd, mem, 2):  # PW_RENDERFULLCONTENT
            raise ctypes.WinError()
        gdi32.SelectObject(mem, old)
        # BITMAPINFOHEADER: top-down, 32-bit uncompressed BGRX pixels.
        import struct
        info = ctypes.create_string_buffer(struct.pack(
            "<IiiHHIIiiII", 40, width, -height, 1, 32, 0, 0, 0, 0, 0, 0))
        pixels = ctypes.create_string_buffer(width * height * 4)
        if gdi32.GetDIBits(mem, bitmap, 0, height, pixels, info, 0) != height:
            raise ctypes.WinError()
        window = Image.frombytes("RGB", (width, height), pixels.raw, "raw", "BGRX")
        return window
    finally:
        gdi32.SelectObject(mem, old)
        gdi32.DeleteObject(bitmap)
        gdi32.DeleteDC(mem)
        user32.ReleaseDC(hwnd, dc)
