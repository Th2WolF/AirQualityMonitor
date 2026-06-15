#include <Arduino.h>
#include <Wire.h>
#include <WiFi.h>
#include <HTTPClient.h>
#include <SensirionI2cScd4x.h>

// 1) Wi-Fi configuration
const char* WIFI_SSID = "PASTE_WIFI_NAME_HERE";
const char* WIFI_PASSWORD = "PASTE_WIFI_PASSWORD_HERE";

// 2) app configuration
// Use the IPv4 address shown in settings
const char* SERVER_URL = "http://PASTE_PC_IP_HERE:5055/api/device/measurement";

// 3) Device configuration from Admin > Devices in the WinForms app
const char* DEVICE_ID = "esp32-living";
const char* API_KEY = "PASTE_DEVICE_API_KEY_HERE";

// 4) ESP32 I2C pins
const int SDA_PIN = 21; // ESP32 P21 -> SCD41 SDA
const int SCL_PIN = 22; // ESP32 P22 -> SCD41 SCL

// 5) Timing
const unsigned long POST_INTERVAL_MS = 15000; // Send one real reading every 15 seconds
const int16_t SENSIRION_SUCCESS = 0;

SensirionI2cScd4x sensor;
unsigned long lastPostMs = 0;

void connectWiFi();
bool ensureWiFiConnected();
bool startSensor();
bool readSensor(uint16_t& co2, float& temperature, float& humidity);
void postMeasurement(uint16_t co2, float temperature, float humidity, const char* sensorStatus);
void printError(const char* step, int16_t error);

void setup() {
  Serial.begin(115200);
  delay(1000);

  Serial.println();
  Serial.println("AirQualityMonitor ESP32 firmware starting...");
  Serial.println("Expected wiring:");
  Serial.println("SCD41 VIN -> ESP32 3V3");
  Serial.println("SCD41 GND -> ESP32 GND");
  Serial.println("SCD41 SDA -> ESP32 P21/GPIO21");
  Serial.println("SCD41 SCL -> ESP32 P22/GPIO22");
  Serial.println();

  Wire.begin(SDA_PIN, SCL_PIN);

  connectWiFi();

  if (!startSensor()) {
    Serial.println("Sensor start failed. The firmware will keep running and retry after reset.");
  }
}

void loop() {
  if (!ensureWiFiConnected()) {
    delay(5000);
    return;
  }

  if (millis() - lastPostMs < POST_INTERVAL_MS) {
    delay(250);
    return;
  }

  lastPostMs = millis();

  uint16_t co2 = 0;
  float temperature = 0.0f;
  float humidity = 0.0f;

  if (readSensor(co2, temperature, humidity)) {
    Serial.print("Reading -> CO2: ");
    Serial.print(co2);
    Serial.print(" ppm | Temp: ");
    Serial.print(temperature, 1);
    Serial.print(" C | Humidity: ");
    Serial.print(humidity, 1);
    Serial.println(" %");

    postMeasurement(co2, temperature, humidity, "OK");
  } else {
    Serial.println("Sensor read failed or data not ready. No POST sent this cycle.");
  }
}

void connectWiFi() {
  Serial.print("Connecting to Wi-Fi: ");
  Serial.println(WIFI_SSID);

  WiFi.mode(WIFI_STA);
  WiFi.begin(WIFI_SSID, WIFI_PASSWORD);

  unsigned long startMs = millis();
  while (WiFi.status() != WL_CONNECTED && millis() - startMs < 20000) {
    Serial.print(".");
    delay(500);
  }

  Serial.println();

  if (WiFi.status() == WL_CONNECTED) {
    Serial.println("Wi-Fi connected.");
    Serial.print("ESP32 IP: ");
    Serial.println(WiFi.localIP());
    Serial.print("RSSI: ");
    Serial.println(WiFi.RSSI());
  } else {
    Serial.println("Wi-Fi connection failed. Check SSID/password and network.");
  }
}

bool ensureWiFiConnected() {
  if (WiFi.status() == WL_CONNECTED) return true;

  Serial.println("Wi-Fi disconnected. Reconnecting...");
  WiFi.disconnect();
  delay(1000);
  WiFi.begin(WIFI_SSID, WIFI_PASSWORD);

  unsigned long startMs = millis();
  while (WiFi.status() != WL_CONNECTED && millis() - startMs < 15000) {
    Serial.print(".");
    delay(500);
  }

  Serial.println();
  return WiFi.status() == WL_CONNECTED;
}

bool startSensor() {
  sensor.begin(Wire, SCD41_I2C_ADDR_62);

  int16_t error = sensor.stopPeriodicMeasurement();
  if (error != SENSIRION_SUCCESS) {
    Serial.print("stopPeriodicMeasurement returned: ");
    Serial.println(error);
    Serial.println("Continuing anyway...");
  }

  delay(500);

  error = sensor.startPeriodicMeasurement();
  if (error != SENSIRION_SUCCESS) {
    printError("startPeriodicMeasurement", error);
    return false;
  }

  Serial.println("SCD41 periodic measurement started.");
  return true;
}

bool readSensor(uint16_t& co2, float& temperature, float& humidity) {
  bool dataReady = false;
  int16_t error = sensor.getDataReadyStatus(dataReady);
  if (error != SENSIRION_SUCCESS) {
    printError("getDataReadyStatus", error);
    return false;
  }

  if (!dataReady) {
    Serial.println("SCD41 data not ready yet.");
    return false;
  }

  error = sensor.readMeasurement(co2, temperature, humidity);
  if (error != SENSIRION_SUCCESS) {
    printError("readMeasurement", error);
    return false;
  }

  return true;
}

void postMeasurement(uint16_t co2, float temperature, float humidity, const char* sensorStatus) {
  if (WiFi.status() != WL_CONNECTED) {
    Serial.println("Cannot POST: Wi-Fi is not connected.");
    return;
  }

  char payload[512];
  snprintf(
    payload,
    sizeof(payload),
    "{\"device_id\":\"%s\",\"api_key\":\"%s\",\"co2_ppm\":%u,\"temp_c\":%.2f,\"humidity_rh\":%.2f,\"wifi_rssi\":%d,\"uptime_seconds\":%lu,\"sensor_status\":\"%s\"}",
    DEVICE_ID,
    API_KEY,
    co2,
    temperature,
    humidity,
    WiFi.RSSI(),
    millis() / 1000UL,
    sensorStatus
  );

  Serial.print("POST -> ");
  Serial.println(SERVER_URL);
  Serial.print("Payload: ");
  Serial.println(payload);

  HTTPClient http;
  http.setTimeout(8000);
  http.begin(SERVER_URL);
  http.addHeader("Content-Type", "application/json");

  int httpCode = http.POST((uint8_t*)payload, strlen(payload));

  Serial.print("HTTP status: ");
  Serial.println(httpCode);

  if (httpCode > 0) {
    String response = http.getString();
    Serial.print("Server response: ");
    Serial.println(response);
  } else {
    Serial.print("POST failed: ");
    Serial.println(http.errorToString(httpCode));
  }

  http.end();
}

void printError(const char* step, int16_t error) {
  Serial.print(step);
  Serial.print(" failed. Error code: ");
  Serial.println(error);
}
