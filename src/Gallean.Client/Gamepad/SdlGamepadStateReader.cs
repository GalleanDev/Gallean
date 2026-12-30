using System.Runtime.InteropServices;

namespace Gallean.Client;

internal sealed unsafe class SdlGamepadStateReader : IGamepadStateReader, IDisposable
{
    private const uint SdlInitGameController = 0x00002000u;
    private const int SdlTrue = 1;

    private const int ButtonA = 0;
    private const int ButtonB = 1;
    private const int ButtonX = 2;
    private const int ButtonY = 3;
    private const int ButtonBack = 4;
    private const int ButtonStart = 6;
    private const int ButtonLeftShoulder = 9;
    private const int ButtonRightShoulder = 10;
    private const int ButtonDpadUp = 11;
    private const int ButtonDpadDown = 12;
    private const int ButtonDpadLeft = 13;
    private const int ButtonDpadRight = 14;
    private const int ButtonTouchpad = 20;

    private const int AxisLeftX = 0;
    private const int AxisLeftY = 1;
    private const int AxisRightX = 2;
    private const int AxisRightY = 3;
    private const int AxisTriggerLeft = 4;
    private const int AxisTriggerRight = 5;
    private const int TriggerDeadZone = 8000;

    private const int ControllerTypePs3 = 3;
    private const int ControllerTypePs4 = 4;
    private const int ControllerTypePs5 = 7;
    private const int SdlHintOverride = 2;

    private readonly List<OpenedController> controllers = [];
    private readonly Exception? initializationError;
    private readonly ILog? log;
    private readonly string? loadedLibraryName;
    private readonly TimeProvider timeProvider;

    private nint libraryHandle;
    private bool subSystemInitialized;
    private bool disposed;
    private bool loggedReadError;
    private bool linuxClassicMode;
    private long nextDiscoveryAt;
    private bool triedLinuxClassicFallback;
    private DateTimeOffset? linuxClassicRetryAt;
    private string? lastUnmappedSummary;
    private GamepadGlyphStyle? lastActiveGlyphStyle;

    private delegate* unmanaged[Cdecl]<uint, int> initSubSystem;
    private delegate* unmanaged[Cdecl]<uint, void> quitSubSystem;
    private delegate* unmanaged[Cdecl]<byte*, byte*, int> setHint;
    private delegate* unmanaged[Cdecl]<byte*, byte*, int, int> setHintWithPriority;
    private delegate* unmanaged[Cdecl]<void> pumpEvents;
    private delegate* unmanaged[Cdecl]<void> gameControllerUpdate;
    private delegate* unmanaged[Cdecl]<int> numJoysticks;
    private delegate* unmanaged[Cdecl]<int, int> isGameController;
    private delegate* unmanaged[Cdecl]<int, int> joystickGetDeviceInstanceId;
    private delegate* unmanaged[Cdecl]<int, nint> joystickNameForIndex;
    private delegate* unmanaged[Cdecl]<int, ushort> joystickGetDeviceVendor;
    private delegate* unmanaged[Cdecl]<int, ushort> joystickGetDeviceProduct;
    private delegate* unmanaged[Cdecl]<nint, nint> gameControllerGetJoystick;
    private delegate* unmanaged[Cdecl]<nint, int> joystickInstanceId;
    private delegate* unmanaged[Cdecl]<int, nint> gameControllerOpen;
    private delegate* unmanaged[Cdecl]<nint, void> gameControllerClose;
    private delegate* unmanaged[Cdecl]<nint, int> gameControllerGetAttached;
    private delegate* unmanaged[Cdecl]<nint, int, byte> gameControllerGetButton;
    private delegate* unmanaged[Cdecl]<nint, int, short> gameControllerGetAxis;
    private delegate* unmanaged[Cdecl]<nint, int> gameControllerGetType;
    private delegate* unmanaged[Cdecl]<nint, nint> gameControllerName;
    private delegate* unmanaged[Cdecl]<nint, nint> gameControllerMapping;
    private delegate* unmanaged[Cdecl]<nint, void> sdlFree;

    internal SdlGamepadStateReader(ILog? log = null, TimeProvider? timeProvider = null)
    {
        this.log = log;
        this.timeProvider = timeProvider ?? TimeProvider.System;

        try
        {
            (libraryHandle, loadedLibraryName) = LoadSdlLibrary();

            initSubSystem = (delegate* unmanaged[Cdecl]<uint, int>)NativeLibrary.GetExport(libraryHandle, "SDL_InitSubSystem");
            quitSubSystem = (delegate* unmanaged[Cdecl]<uint, void>)NativeLibrary.GetExport(libraryHandle, "SDL_QuitSubSystem");
            gameControllerUpdate = (delegate* unmanaged[Cdecl]<void>)NativeLibrary.GetExport(libraryHandle, "SDL_GameControllerUpdate");
            gameControllerGetJoystick = (delegate* unmanaged[Cdecl]<nint, nint>)NativeLibrary.GetExport(libraryHandle, "SDL_GameControllerGetJoystick");
            joystickInstanceId = (delegate* unmanaged[Cdecl]<nint, int>)NativeLibrary.GetExport(libraryHandle, "SDL_JoystickInstanceID");
            numJoysticks = (delegate* unmanaged[Cdecl]<int>)NativeLibrary.GetExport(libraryHandle, "SDL_NumJoysticks");
            isGameController = (delegate* unmanaged[Cdecl]<int, int>)NativeLibrary.GetExport(libraryHandle, "SDL_IsGameController");
            gameControllerOpen = (delegate* unmanaged[Cdecl]<int, nint>)NativeLibrary.GetExport(libraryHandle, "SDL_GameControllerOpen");
            gameControllerClose = (delegate* unmanaged[Cdecl]<nint, void>)NativeLibrary.GetExport(libraryHandle, "SDL_GameControllerClose");
            gameControllerGetAttached = (delegate* unmanaged[Cdecl]<nint, int>)NativeLibrary.GetExport(libraryHandle, "SDL_GameControllerGetAttached");
            gameControllerGetButton = (delegate* unmanaged[Cdecl]<nint, int, byte>)NativeLibrary.GetExport(libraryHandle, "SDL_GameControllerGetButton");
            gameControllerGetAxis = (delegate* unmanaged[Cdecl]<nint, int, short>)NativeLibrary.GetExport(libraryHandle, "SDL_GameControllerGetAxis");

            if (NativeLibrary.TryGetExport(libraryHandle, "SDL_PumpEvents", out nint pumpEventsExport))
            {
                pumpEvents = (delegate* unmanaged[Cdecl]<void>)pumpEventsExport;
            }

            if (NativeLibrary.TryGetExport(libraryHandle, "SDL_JoystickGetDeviceInstanceID", out nint deviceInstanceIdExport))
            {
                joystickGetDeviceInstanceId = (delegate* unmanaged[Cdecl]<int, int>)deviceInstanceIdExport;
            }

            if (NativeLibrary.TryGetExport(libraryHandle, "SDL_GameControllerGetType", out nint getTypeExport))
            {
                gameControllerGetType = (delegate* unmanaged[Cdecl]<nint, int>)getTypeExport;
            }

            if (NativeLibrary.TryGetExport(libraryHandle, "SDL_GameControllerName", out nint nameExport))
            {
                gameControllerName = (delegate* unmanaged[Cdecl]<nint, nint>)nameExport;
            }

            if (NativeLibrary.TryGetExport(libraryHandle, "SDL_GameControllerMapping", out nint mappingExport))
            {
                gameControllerMapping = (delegate* unmanaged[Cdecl]<nint, nint>)mappingExport;
            }

            if (NativeLibrary.TryGetExport(libraryHandle, "SDL_free", out nint freeExport))
            {
                sdlFree = (delegate* unmanaged[Cdecl]<nint, void>)freeExport;
            }

            if (NativeLibrary.TryGetExport(libraryHandle, "SDL_SetHint", out nint setHintExport))
            {
                setHint = (delegate* unmanaged[Cdecl]<byte*, byte*, int>)setHintExport;
                SetSdlHint("SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS\0"u8, "1\0"u8);
            }

            if (NativeLibrary.TryGetExport(libraryHandle, "SDL_SetHintWithPriority", out nint setHintPriorityExport))
            {
                setHintWithPriority = (delegate* unmanaged[Cdecl]<byte*, byte*, int, int>)setHintPriorityExport;
            }

            if (NativeLibrary.TryGetExport(libraryHandle, "SDL_JoystickNameForIndex", out nint joystickNameExport))
            {
                joystickNameForIndex = (delegate* unmanaged[Cdecl]<int, nint>)joystickNameExport;
            }

            if (NativeLibrary.TryGetExport(libraryHandle, "SDL_JoystickGetDeviceVendor", out nint vendorExport))
            {
                joystickGetDeviceVendor = (delegate* unmanaged[Cdecl]<int, ushort>)vendorExport;
            }

            if (NativeLibrary.TryGetExport(libraryHandle, "SDL_JoystickGetDeviceProduct", out nint productExport))
            {
                joystickGetDeviceProduct = (delegate* unmanaged[Cdecl]<int, ushort>)productExport;
            }

            IgnoreSteamVirtualGamepadIdentity();

            int initResult = initSubSystem(SdlInitGameController);

            if (initResult != 0)
            {
                throw new InvalidOperationException($"SDL_InitSubSystem(SDL_INIT_GAMECONTROLLER) failed with code {initResult}.");
            }

            subSystemInitialized = true;

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                log?.Write($"Gamepad subsystem initialized ({loadedLibraryName}): joysticks={numJoysticks()}.");
            }
        }
        catch (Exception exception)
        {
            if (libraryHandle != 0)
            {
                NativeLibrary.Free(libraryHandle);
                libraryHandle = 0;
            }

            initializationError = exception;
        }
    }

    internal Exception? InitializationError => initializationError;

    public GamepadSnapshot? ReadSnapshot()
    {
        if (!subSystemInitialized || disposed)
        {
            return null;
        }

        try
        {
            if (pumpEvents != null)
            {
                pumpEvents();
            }

            gameControllerUpdate();

            RemoveDetachedControllers();
            bool openedAny = false;
            long now = Environment.TickCount64;
            if (now >= nextDiscoveryAt)
            {
                nextDiscoveryAt = now + 250;
                openedAny = DiscoverControllers();
                if (controllers.Count == 0 && TryLinuxClassicFallback())
                {
                    openedAny = DiscoverControllers();
                }
            }

            if (controllers.Count == 0)
            {
                return null;
            }

            if (openedAny)
            {
                gameControllerUpdate();
            }

            return ReadMergedSnapshot();
        }
        catch (Exception exception)
        {
            if (!loggedReadError)
            {
                loggedReadError = true;
                log?.Write($"Gamepad read failed: {exception}");
            }

            return null;
        }
    }

    private void SetSdlHint(ReadOnlySpan<byte> name, ReadOnlySpan<byte> value)
    {
        if (setHint == null)
        {
            return;
        }

        fixed (byte* hintName = name)
        fixed (byte* hintValue = value)
        {
            setHint(hintName, hintValue);
        }
    }

    private void SetSdlHintWithPriority(ReadOnlySpan<byte> name, ReadOnlySpan<byte> value, int priority)
    {
        if (setHintWithPriority == null)
        {
            return;
        }

        fixed (byte* hintName = name)
        fixed (byte* hintValue = value)
        {
            setHintWithPriority(hintName, hintValue, priority);
        }
    }

    private void IgnoreSteamVirtualGamepadIdentity()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Linux) || string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SteamVirtualGamepadInfo")))
        {
            return;
        }

        // Non-Steam shortcuts get SteamVirtualGamepadInfo. sdl2-compat then reports the
        // virtual Xbox pad as that file's VID/PID, and Steam lists the same id in
        // SDL_GAMECONTROLLER_IGNORE_DEVICES, so the pad stays a plain joystick.
        Environment.SetEnvironmentVariable("SteamVirtualGamepadInfo", null);
        SetSdlHintWithPriority("SteamVirtualGamepadInfo\0"u8, "\0"u8, SdlHintOverride);
        log?.Write("Gamepad left the Steam virtual pad on its own identity.");
    }

    private bool TryLinuxClassicFallback()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Linux) || linuxClassicMode || setHint == null)
        {
            return false;
        }

        DateTimeOffset now = timeProvider.GetUtcNow();

        if (triedLinuxClassicFallback)
        {
            if (linuxClassicRetryAt is null || now < linuxClassicRetryAt.Value)
            {
                return false;
            }

            linuxClassicRetryAt = null;
        }
        else
        {
            triedLinuxClassicFallback = true;
            linuxClassicRetryAt = now + TimeSpan.FromSeconds(2);
            return false;
        }

        if (numJoysticks() > 0)
        {
            linuxClassicRetryAt = now + TimeSpan.FromSeconds(2);
            return false;
        }

        quitSubSystem(SdlInitGameController);
        SetSdlHint("SDL_JOYSTICK_LINUX_CLASSIC\0"u8, "1\0"u8);

        if (initSubSystem(SdlInitGameController) != 0)
        {
            SetSdlHint("SDL_JOYSTICK_LINUX_CLASSIC\0"u8, "0\0"u8);
            initSubSystem(SdlInitGameController);
            return false;
        }

        if (pumpEvents != null)
        {
            pumpEvents();
        }

        gameControllerUpdate();

        int classicCount = numJoysticks();

        if (classicCount > 0)
        {
            linuxClassicMode = true;
            linuxClassicRetryAt = null;
            log?.Write($"Gamepad switched to classic Linux joystick mode ({loadedLibraryName}): joysticks={classicCount}.");
            return true;
        }

        quitSubSystem(SdlInitGameController);
        SetSdlHint("SDL_JOYSTICK_LINUX_CLASSIC\0"u8, "0\0"u8);
        initSubSystem(SdlInitGameController);
        return false;
    }

    private GamepadSnapshot ReadMergedSnapshot()
    {
        bool a = false;
        bool b = false;
        bool x = false;
        bool y = false;
        bool start = false;
        bool select = false;
        bool leftShoulder = false;
        bool rightShoulder = false;
        bool leftTrigger = false;
        bool rightTrigger = false;
        bool dpadUp = false;
        bool dpadDown = false;
        bool dpadLeft = false;
        bool dpadRight = false;
        int leftStickX = 0;
        int leftStickY = 0;
        long leftStickMagSq = 0;
        int rightStickX = 0;
        int rightStickY = 0;
        long rightStickMagSq = 0;
        GamepadGlyphStyle? fallbackStyle = null;

        foreach (OpenedController entry in controllers)
        {
            nint handle = entry.Handle;
            bool curA = gameControllerGetButton(handle, ButtonA) == 1;
            bool curB = gameControllerGetButton(handle, ButtonB) == 1;
            bool curX = gameControllerGetButton(handle, ButtonX) == 1;
            bool curY = gameControllerGetButton(handle, ButtonY) == 1;
            bool curStart = gameControllerGetButton(handle, ButtonStart) == 1;
            bool curSelect = gameControllerGetButton(handle, ButtonBack) == 1 || gameControllerGetButton(handle, ButtonTouchpad) == 1;
            bool curLs = gameControllerGetButton(handle, ButtonLeftShoulder) == 1;
            bool curRs = gameControllerGetButton(handle, ButtonRightShoulder) == 1;
            bool curLt = gameControllerGetAxis(handle, AxisTriggerLeft) > TriggerDeadZone;
            bool curRt = gameControllerGetAxis(handle, AxisTriggerRight) > TriggerDeadZone;
            bool curUp = gameControllerGetButton(handle, ButtonDpadUp) == 1;
            bool curDown = gameControllerGetButton(handle, ButtonDpadDown) == 1;
            bool curLeft = gameControllerGetButton(handle, ButtonDpadLeft) == 1;
            bool curRight = gameControllerGetButton(handle, ButtonDpadRight) == 1;
            int curLx = gameControllerGetAxis(handle, AxisLeftX);
            int curLy = gameControllerGetAxis(handle, AxisLeftY);
            int curRx = gameControllerGetAxis(handle, AxisRightX);
            int curRy = gameControllerGetAxis(handle, AxisRightY);

            a |= curA;
            b |= curB;
            x |= curX;
            y |= curY;
            start |= curStart;
            select |= curSelect;
            leftShoulder |= curLs;
            rightShoulder |= curRs;
            leftTrigger |= curLt;
            rightTrigger |= curRt;
            dpadUp |= curUp;
            dpadDown |= curDown;
            dpadLeft |= curLeft;
            dpadRight |= curRight;

            long curLeftMagSq = (long)curLx * curLx + (long)curLy * curLy;

            if (curLeftMagSq > leftStickMagSq)
            {
                leftStickMagSq = curLeftMagSq;
                leftStickX = curLx;
                leftStickY = curLy;
            }

            long curRightMagSq = (long)curRx * curRx + (long)curRy * curRy;

            if (curRightMagSq > rightStickMagSq)
            {
                rightStickMagSq = curRightMagSq;
                rightStickX = curRx;
                rightStickY = curRy;
            }

            GamepadGlyphStyle style = entry.GlyphStyle;
            fallbackStyle ??= style;

            bool hasActivity = curA || curB || curX || curY || curStart || curSelect ||
                               curLs || curRs || curLt || curRt ||
                               curUp || curDown || curLeft || curRight ||
                               curLeftMagSq > (long)GamepadSnapshot.DefaultDeadZone * GamepadSnapshot.DefaultDeadZone ||
                               curRightMagSq > (long)GamepadSnapshot.DefaultDeadZone * GamepadSnapshot.DefaultDeadZone;

            if (hasActivity)
            {
                lastActiveGlyphStyle = style;
            }
        }

        return new GamepadSnapshot(
            A: a,
            B: b,
            Y: y,
            Start: start,
            DpadUp: dpadUp,
            DpadDown: dpadDown,
            DpadLeft: dpadLeft,
            DpadRight: dpadRight,
            LeftStickX: leftStickX,
            LeftStickY: leftStickY,
            RightShoulder: rightShoulder,
            RightStickX: rightStickX,
            RightStickY: rightStickY,
            Select: select,
            LeftShoulder: leftShoulder,
            X: x,
            LeftTrigger: leftTrigger,
            GlyphStyle: lastActiveGlyphStyle ?? fallbackStyle ?? GamepadGlyphStyle.Xbox,
            RightTrigger: rightTrigger);
    }

    private GamepadGlyphStyle ResolveGlyphStyle(nint handle)
    {
        if (gameControllerGetType == null || handle == 0)
        {
            return GamepadGlyphStyle.Xbox;
        }

        return gameControllerGetType(handle) is ControllerTypePs3 or ControllerTypePs4 or ControllerTypePs5
            ? GamepadGlyphStyle.PlayStation
            : GamepadGlyphStyle.Xbox;
    }

    private void RemoveDetachedControllers()
    {
        for (int index = controllers.Count - 1; index >= 0; index--)
        {
            OpenedController entry = controllers[index];

            if (gameControllerGetAttached(entry.Handle) != SdlTrue)
            {
                CloseControllerHandle(entry.Handle);
                controllers.RemoveAt(index);
            }
        }

        if (controllers.Count == 0)
        {
            lastActiveGlyphStyle = null;
        }

    }

    private bool DiscoverControllers()
    {
        int count = numJoysticks();
        bool openedAny = false;

        for (int index = 0; index < count; index++)
        {
            if (isGameController(index) != SdlTrue)
            {
                continue;
            }

            int instanceId = joystickGetDeviceInstanceId != null ? joystickGetDeviceInstanceId(index) : -1;

            if (instanceId >= 0 && HasControllerInstance(instanceId))
            {
                continue;
            }

            try
            {
                nint handle = gameControllerOpen(index);

                if (handle != 0 && gameControllerGetAttached(handle) == SdlTrue)
                {
                    if (instanceId < 0)
                    {
                        instanceId = joystickInstanceId(gameControllerGetJoystick(handle));
                        if (instanceId < 0 || HasControllerInstance(instanceId))
                        {
                            CloseControllerHandle(handle);
                            continue;
                        }
                    }

                    controllers.Add(new OpenedController(instanceId, handle, ResolveGlyphStyle(handle)));
                    LogControllerInfo(handle, index, instanceId);
                    openedAny = true;
                    continue;
                }

                if (handle != 0)
                {
                    CloseControllerHandle(handle);
                }
            }
            catch
            {
            }
        }

        if (!openedAny && controllers.Count == 0)
        {
            LogUnmappedJoysticks(count);
        }

        return openedAny;
    }

    private void LogUnmappedJoysticks(int count)
    {
        if (log is null || joystickNameForIndex == null || count <= 0)
        {
            return;
        }

        string summary = string.Empty;

        for (int index = 0; index < count; index++)
        {
            if (isGameController(index) == SdlTrue)
            {
                continue;
            }

            string name = Marshal.PtrToStringUTF8(joystickNameForIndex(index)) ?? string.Empty;
            int vendor = joystickGetDeviceVendor != null ? joystickGetDeviceVendor(index) : -1;
            int product = joystickGetDeviceProduct != null ? joystickGetDeviceProduct(index) : -1;

            if (summary.Length > 0)
            {
                summary += "; ";
            }

            summary += $"index={index} name='{name}' vid={vendor:x4} pid={product:x4}";
        }

        if (summary.Length == 0 || summary == lastUnmappedSummary)
        {
            return;
        }

        lastUnmappedSummary = summary;
        log.Write($"Gamepad joystick is not a game controller: {summary}.");
    }

    private bool HasControllerInstance(int instanceId)
    {
        foreach (OpenedController entry in controllers)
        {
            if (entry.InstanceId == instanceId)
            {
                return true;
            }
        }

        return false;
    }

    private void LogControllerInfo(nint handle, int index, int instanceId)
    {
        if (log is null)
        {
            return;
        }

        string name = gameControllerName != null
            ? Marshal.PtrToStringUTF8(gameControllerName(handle)) ?? string.Empty
            : string.Empty;
        int controllerType = gameControllerGetType != null ? gameControllerGetType(handle) : -1;
        string mapping = string.Empty;

        if (gameControllerMapping != null)
        {
            nint mappingPtr = gameControllerMapping(handle);

            if (mappingPtr != 0)
            {
                try
                {
                    mapping = Marshal.PtrToStringUTF8(mappingPtr) ?? string.Empty;
                }
                finally
                {
                    if (sdlFree != null)
                    {
                        sdlFree(mappingPtr);
                    }
                }
            }
        }

        log.Write($"Gamepad connected ({loadedLibraryName}): index={index}, id={instanceId}, name='{name}', type={controllerType}, mapping='{mapping}'.");
    }

    private void CloseAllControllers()
    {
        foreach (OpenedController entry in controllers)
        {
            CloseControllerHandle(entry.Handle);
        }

        controllers.Clear();
        lastActiveGlyphStyle = null;
    }

    private void CloseControllerHandle(nint handle)
    {
        if (handle != 0)
        {
            try
            {
                if (gameControllerClose != null)
                {
                    gameControllerClose(handle);
                }
            }
            catch
            {
            }
        }
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        CloseAllControllers();

        if (subSystemInitialized)
        {
            subSystemInitialized = false;

            try
            {
                if (quitSubSystem != null)
                {
                    quitSubSystem(SdlInitGameController);
                }
            }
            catch
            {
            }
        }

        if (libraryHandle != 0)
        {
            NativeLibrary.Free(libraryHandle);
            libraryHandle = 0;
        }
    }

    private static (nint Handle, string Name) LoadSdlLibrary()
    {
        string[] candidates = GetNativeLibraryNames();

        foreach (string name in candidates)
        {
            if (NativeLibrary.TryLoad(name, typeof(SdlGamepadStateReader).Assembly, searchPath: null, out nint handle))
            {
                return (handle, name);
            }
        }

        throw new DllNotFoundException($"Unable to load SDL2 native library (tried: {string.Join(", ", candidates)}).");
    }

    private static string[] GetNativeLibraryNames()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return ["SDL2.dll"];
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            return ["libSDL2-2.0.so.0", "libSDL2-2.0.so"];
        }

        return ["libSDL2-2.0.dylib", "libSDL2.dylib"];
    }

    private readonly record struct OpenedController(int InstanceId, nint Handle, GamepadGlyphStyle GlyphStyle);
}
