## Connecting to a Bluetooth OBD-II Module on Linux

This guide assumes you have BlueZ installed (most Linux distros do) and will 
use `bluetoothctl` and `rfcomm` commands.

1. Open Bluetooth Control

    ```bash
    bluetoothctl
    ```

    Inside `bluetoothctl`, you can enter the following commands interactively.

2. Power on the Bluetooth adapter

    ```bash
    power on
    ```

    - Turns on your Linux Bluetooth adapter.
   
    - Verify with:
        ```bash
        show
        ```
    
    Look for `Powered: yes`.

3. Make your adapter discoverable (optional)
    ```bash
    discoverable on
    ```

    - Allows other devices to see your adapter if needed.
    - Useful if you want to connect from phone or other modules.

4. Scan for devices
    
    ```bash
    scan on
    ```
    
    - Start scanning for nearby Bluetooth devices.
    
    - You should see your OBD-II module appear (e.g., OBDII-1234 or ELM327).
    
    - Wait a few seconds for it to show up.
    
    - Stop scanning once you have the MAC address:
    
        ```bash
        scan off
        ```
   
    - Example output:
    
        ```
        [NEW] Device 00:1D:A5:68:98:8B ELM327
        ```
    - Note the MAC address (`00:1D:A5:68:98:8B`) for the next steps.

5. Pair with the device
     ```bash
    pair 00:1D:A5:68:98:8B
    ``` 
   
    - If your device asks for a PIN, the default is usually `1234` or `0000`.
    
    - You should see:
        ```
        Pairing successful
        ```

6. Trust the device
    ```bash
    trust 00:1D:A5:68:98:8B
    ```
   
    - Marks the device as trusted so it can auto-connect in the future.

7. Connect to the device
    ```bash
    connect 00:1D:A5:68:98:8B
    ```
   
    - After this, the device is connected and ready for communication.

8. Create an RFCOMM device

    - You can now map the Bluetooth device to a serial port:
    
        ```bash
        sudo rfcomm bind /dev/rfcomm1 00:1D:A5:68:98:8B 1
        ```
    - `/dev/rfcomm1` is the serial device you will need to pass.
    
    - The last 1 is the channel (usually 1 for OBD-II adapters).
    
    - Verify the device exists:
        ```bash
        ls -l /dev/rfcomm1
        ```
   
9. Check if the device is working
    
    - Basic test with `screen`:
        ```bash
        screen /dev/rfcomm1 38400
        ```
   
         Press `Enter`, then type `ATI` and press `Enter`.
    
        - The device should respond with something like ELM327 v1.5.
    
        - Exit screen with `Ctrl+A` then `K`.
    
    - Check connection info:
    
        ```bash
        rfcomm
        ```
    
        - Should show `/dev/rfcomm1` bound to your MAC address.
    
    - Optional: check Bluetooth device status:
        ```bash
        bluetoothctl
        ```
   
        ```bash
        info 00:1D:A5:68:98:8B
        ```

        Shows `Connected: yes` and other info.

10. Unbind / Rebind (if needed)

    ```bash
    sudo rfcomm release /dev/rfcomm1
    ```

    ```bash
    sudo rfcomm bind /dev/rfcomm1 00:1D:A5:68:98:8B 1
    ```
    - Useful if the connection breaks.

### Notes

- Most `OBD-II` Bluetooth adapters use `38400` or `9600` baud.

- Once `/dev/rfcomm1` exists, you can open it as a serial port like a regular COM port.

- Pairing and trusting the device ensures it will reconnect automatically next time.

