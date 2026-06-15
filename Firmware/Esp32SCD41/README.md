Path SCD41 -> ESP32 -> Wi-Fi -> AirQualityMonitor WinForms app -> SQLite.

## Wiring
- SCD41 VIN -> ESP32 3V3
- SCD41 GND -> ESP32 GND
- SCD41 SDA -> ESP32 P21 / GPIO21
- SCD41 SCL -> ESP32 P22 / GPIO22
- SCD41 3Vo / 3V -> unused
## Arduino libraries
- ESP32 board package by Espressif Systems
- Sensirion I2C SCD4x
## Firmware file
Esp32SCD41HttpPost/Esp32SCD41HttpPost.ino
const char* WIFI_SSID = "PASTE_WIFI_NAME_HERE";
const char* WIFI_PASSWORD = "PASTE_WIFI_PASSWORD_HERE";
const char* SERVER_URL = "http://PASTE_PC_IP_HERE:5055/api/device/measurement";
const char* DEVICE_ID = "esp32-living";
const char* API_KEY = "PASTE_DEVICE_API_KEY_HERE";
## App setup

In the WinForms app:

1. Start the app and log in as Admin.
2. Create/select a region.
3. Add a device, for example:
   - DeviceId: `esp32-living`
   - Name: `Real Living Sensor`
4. Copy the generated API key into the firmware.
5. Start the app before powering the ESP32.

## Network setup
The app listens on port 5055 for network devices.
`http://192.168.1.25:5055/api/device/measurement`
Your ESP32 and PC/laptop must be on the same Wi-Fi/network.
If the ESP32 shows connection refused or timeout:
- Check the PC IPv4 address with `ipconfig`.
- Confirm the app is running.
- Allow the app through Windows Firewall for Private networks.
- Make sure the Wi-Fi network does not isolate devices from each other.
