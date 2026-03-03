#include <ESP32Servo.h>
#include <WiFi.h>
#include <DS1302.h>
#include <EEPROM.h>

// Definição dos pinos
#define SERVO1_PIN 25
#define SERVO2_PIN 26
#define SERVO3_PIN 27
#define LDR1_PIN 32
#define LDR2_PIN 33
#define LDR3_PIN 35
#define BUZZER_PIN 22
#define BUTTON1_PIN 5
#define PRESENCE_PIN 14

// Pinos do RTC DS1302
#define RTC_CE_PIN 15
#define RTC_IO_PIN 2
#define RTC_SCLK_PIN 4

// Configurações do EEPROM
#define EEPROM_SIZE 1024
#define MAX_ALARMES 25
#define MAX_HISTORICO 25

// Configurações do Access Point
const char* ssid = "Esp32-Medication";
const char* password = "1234567890";

// Servidor TCP
WiFiServer server(23);
WiFiClient client;

// Objetos
DS1302 rtc(RTC_CE_PIN, RTC_IO_PIN, RTC_SCLK_PIN);
Servo servo1;
Servo servo2;
Servo servo3;

// Estrutura do alarme
struct Alarme {
  int id;
  int hora;
  int minuto;
  bool servo1;
  bool servo2;
  bool servo3;
  bool ativo;
};

// Estrutura do histórico
struct Historico {
  int alarmeId;
  int dia;
  int mes;
  int ano;
  int hora;
  int minuto;
  bool ok;
};

// Arrays
Alarme alarmes[MAX_ALARMES];
Historico historico[MAX_HISTORICO];
int numAlarmes = 0;
int numHistorico = 0;
int proximoId = 1;

// Buffer para comandos
String inputBuffer = "";
bool clientConnected = false;

// Variáveis para controle dos servos
bool servosAbertos[3] = {false, false, false};
int alarmeAtivoId = -1;

// Buzzer
bool buzzerAtivo = false;
unsigned long buzzerInicio = 0;
const unsigned long BUZZER_DURACAO = 30000;

// Botão
int lastButtonState = LOW;
unsigned long lastDebounce = 0;
const unsigned long debounceDelay = 50;

// Tempo atual
Time currentTime(2026, 3, 3, 17, 27, 50, Time::kTuesday);

void setup() {
  Serial.begin(115200);
  
  EEPROM.begin(EEPROM_SIZE);
  
  rtc.writeProtect(false);
  rtc.halt(false);
  rtc.time(currentTime);
  
  carregarAlarmes();
  carregarHistorico();
  
  WiFi.softAP(ssid, password);
  server.begin();
  
  configurarPinos();
}

void loop() {
  verificarCliente();
  processarComandos();
  verificarAlarmes();
  verificarFechamento();
  gerenciarBuzzer();
  delay(10);
}

void configurarPinos() {
  servo1.attach(SERVO1_PIN, 500, 2400);
  servo2.attach(SERVO2_PIN, 500, 2400);
  servo3.attach(SERVO3_PIN, 500, 2400);
  
  pinMode(LDR1_PIN, INPUT);
  pinMode(LDR2_PIN, INPUT);
  pinMode(LDR3_PIN, INPUT);
  pinMode(BUTTON1_PIN, INPUT);
  pinMode(PRESENCE_PIN, INPUT);
  pinMode(BUZZER_PIN, OUTPUT);
  
  servo1.write(0);
  servo2.write(0);
  servo3.write(0);
}

void verificarCliente() {
  if (!clientConnected) {
    client = server.available();
    if (client) {
      clientConnected = true;
    }
  }
  
  if (clientConnected && !client.connected()) {
    clientConnected = false;
    client.stop();
  }
}

void processarComandos() {
  if (clientConnected && client.available()) {
    while (client.available()) {
      char c = client.read();
      if (c == '*') {
        if (inputBuffer.length() > 0) {
          processarComando(inputBuffer);
          inputBuffer = "";
        }
      } else {
        inputBuffer += c;
      }
    }
  }
}

void processarComando(String cmd) {
  cmd.trim();
  
  if (cmd.startsWith("A/")) {
    criarAlarme(cmd.substring(2));
  }
  else if (cmd == "B") {
    listarAlarmes();
  }
  else if (cmd == "C") {
    acionarBuzzer();
  }
  else if (cmd.startsWith("D")) {
    deletarAlarme(cmd.substring(1));
  }
  else if (cmd == "E") {
    deletarTodosAlarmes();
  }
  else if (cmd == "F") {
    listarHistorico();
  }
  else if (cmd == "G") {
    apagarHistorico();
  }
  else if (cmd.startsWith("H/")) {
    atualizarHora(cmd.substring(2));
  }
  else if (cmd == "LDR1") {
    client.println(String(analogRead(LDR1_PIN)));
  }
  else if (cmd == "LDR2") {
    client.println(String(analogRead(LDR2_PIN)));
  }
  else if (cmd == "LDR3") {
    client.println(String(analogRead(LDR3_PIN)));
  }
  else if (cmd == "LDR") {
    String vals = String(analogRead(LDR1_PIN)) + "," +
                  String(analogRead(LDR2_PIN)) + "," +
                  String(analogRead(LDR3_PIN));
    client.println(vals);
  }
  else if (cmd == "BT1") {
    client.println(String(digitalRead(BUTTON1_PIN)));
  }
  else if (cmd == "PRES") {
    client.println(String(digitalRead(PRESENCE_PIN)));
  }
  else if (cmd.startsWith("S1:")) {
    int angulo = cmd.substring(3).toInt();
    servo1.write(constrain(angulo, 0, 180));
    client.println("OK");
  }
  else if (cmd.startsWith("S2:")) {
    int angulo = cmd.substring(3).toInt();
    servo2.write(constrain(angulo, 0, 180));
    client.println("OK");
  }
  else if (cmd.startsWith("S3:")) {
    int angulo = cmd.substring(3).toInt();
    servo3.write(constrain(angulo, 0, 180));
    client.println("OK");
  }
}

void criarAlarme(String dados) {
  // Formato: HH:mm/1,2,3  ou HH:mm/1,2  ou HH:mm/1
  int barra = dados.indexOf('/');
  if (barra == -1) {
    client.println("ERRO");
    return;
  }
  
  String horaMin = dados.substring(0, barra);
  String compartimentos = dados.substring(barra + 1);
  
  int doisPontos = horaMin.indexOf(':');
  if (doisPontos == -1) {
    client.println("ERRO");
    return;
  }
  
  int hora = horaMin.substring(0, doisPontos).toInt();
  int minuto = horaMin.substring(doisPontos + 1).toInt();
  
  if (hora < 0 || hora > 23 || minuto < 0 || minuto > 59) {
    client.println("ERRO");
    return;
  }
  
  // Processar compartimentos (formato: 1,2,3)
  bool s1 = false, s2 = false, s3 = false;
  
  int pos1 = compartimentos.indexOf(',');
  int pos2 = compartimentos.indexOf(',', pos1 + 1);
  
  if (pos1 > 0 && pos2 > 0) {
    // Tem 3 compartimentos: 1,2,3
    String comp1 = compartimentos.substring(0, pos1);
    String comp2 = compartimentos.substring(pos1 + 1, pos2);
    String comp3 = compartimentos.substring(pos2 + 1);
    
    s1 = (comp1.toInt() == 1);
    s2 = (comp2.toInt() == 2);
    s3 = (comp3.toInt() == 3);
  }
  else if (pos1 > 0) {
    // Tem 2 compartimentos: 1,2  ou 1,3  ou 2,3
    String comp1 = compartimentos.substring(0, pos1);
    String comp2 = compartimentos.substring(pos1 + 1);
    
    int c1 = comp1.toInt();
    int c2 = comp2.toInt();
    
    s1 = (c1 == 1 || c2 == 1);
    s2 = (c1 == 2 || c2 == 2);
    s3 = (c1 == 3 || c2 == 3);
  }
  else {
    // Tem 1 compartimento
    int c = compartimentos.toInt();
    s1 = (c == 1);
    s2 = (c == 2);
    s3 = (c == 3);
  }
  
  if (numAlarmes >= MAX_ALARMES) {
    client.println("ERRO");
    return;
  }
  
  Alarme novo;
  novo.id = proximoId++;
  novo.hora = hora;
  novo.minuto = minuto;
  novo.servo1 = s1;
  novo.servo2 = s2;
  novo.servo3 = s3;
  novo.ativo = true;
  
  alarmes[numAlarmes++] = novo;
  salvarAlarmes();
  
  client.println(String(novo.id));
}

void listarAlarmes() {
  String resposta = "";
  for (int i = 0; i < numAlarmes; i++) {
    if (alarmes[i].ativo) {
      // Construir string de compartimentos no formato 1,2,3
      String compartimentos = "";
      if (alarmes[i].servo1) {
        if (compartimentos.length() > 0) compartimentos += ",";
        compartimentos += "1";
      }
      if (alarmes[i].servo2) {
        if (compartimentos.length() > 0) compartimentos += ",";
        compartimentos += "2";
      }
      if (alarmes[i].servo3) {
        if (compartimentos.length() > 0) compartimentos += ",";
        compartimentos += "3";
      }
      
      if (resposta.length() > 0) resposta += "#";
      resposta += String(alarmes[i].id) + "," +
                  String(alarmes[i].hora) + "," +
                  String(alarmes[i].minuto) + "," +
                  compartimentos;
    }
  }
  if (resposta.length() == 0) resposta = "0";
  client.println(resposta);
}

void deletarAlarme(String idStr) {
  int id = idStr.toInt();
  for (int i = 0; i < numAlarmes; i++) {
    if (alarmes[i].id == id) {
      alarmes[i].ativo = false;
      salvarAlarmes();
      client.println("OK");
      return;
    }
  }
  client.println("ERRO");
}

void deletarTodosAlarmes() {
  numAlarmes = 0;
  proximoId = 1;
  salvarAlarmes();
  client.println("OK");
}

void listarHistorico() {
  String resposta = "";
  for (int i = 0; i < numHistorico; i++) {
    if (resposta.length() > 0) resposta += "#";
    resposta += String(historico[i].alarmeId) + "," +
                String(historico[i].dia) + "," +
                String(historico[i].mes) + "," +
                String(historico[i].ano) + "," +
                String(historico[i].hora) + "," +
                String(historico[i].minuto) + "," +
                String(historico[i].ok ? 1 : 0);
  }
  if (resposta.length() == 0) resposta = "0";
  client.println(resposta);
}

void apagarHistorico() {
  numHistorico = 0;
  salvarHistorico();
  
  // Opcional: Limpar fisicamente a memória (para garantir)
  for (int i = 516; i < 1024; i++) {
    EEPROM.write(i, 0);
  }
  EEPROM.commit();
  
  client.println("OK");
}

void acionarBuzzer() {
  digitalWrite(BUZZER_PIN, HIGH);
  buzzerAtivo = true;
  buzzerInicio = millis();
  client.println("OK");
}

void atualizarHora(String dados) {
  int barra1 = dados.indexOf('/');
  int barra2 = dados.indexOf('/', barra1 + 1);
  int barra3 = dados.indexOf('/', barra2 + 1);
  int doisPontos = dados.indexOf(':', barra3 + 1);
  
  if (barra1 > 0 && barra2 > 0 && barra3 > 0 && doisPontos > 0) {
    int dia = dados.substring(0, barra1).toInt();
    int mes = dados.substring(barra1 + 1, barra2).toInt();
    int ano = dados.substring(barra2 + 1, barra3).toInt();
    int hora = dados.substring(barra3 + 1, doisPontos).toInt();
    int min = dados.substring(doisPontos + 1).toInt();
    
    Time nova(ano, mes, dia, hora, min, 0, currentTime.day);
    rtc.time(nova);
    currentTime = rtc.time();
    client.println("OK");
  } else {
    client.println("ERRO");
  }
}

void adicionarHistorico(int alarmeId, bool ok) {
  currentTime = rtc.time();
  
  if (numHistorico >= MAX_HISTORICO) {
    for (int i = 1; i < MAX_HISTORICO; i++) {
      historico[i-1] = historico[i];
    }
    numHistorico = MAX_HISTORICO - 1;
  }
  
  Historico h;
  h.alarmeId = alarmeId;
  h.dia = currentTime.date;
  h.mes = currentTime.mon;
  h.ano = currentTime.yr;
  h.hora = currentTime.hr;
  h.minuto = currentTime.min;
  h.ok = ok;
  
  historico[numHistorico++] = h;
  salvarHistorico();
}

void verificarAlarmes() {
  currentTime = rtc.time();
  
  for (int i = 0; i < numAlarmes; i++) {
    if (alarmes[i].ativo && 
        alarmes[i].hora == currentTime.hr && 
        alarmes[i].minuto == currentTime.min) {
      
      if (digitalRead(PRESENCE_PIN) == HIGH) {
        digitalWrite(BUZZER_PIN, HIGH);
        buzzerAtivo = true;
        buzzerInicio = millis();
        alarmeAtivoId = alarmes[i].id;
        
        if (alarmes[i].servo1) { servo1.write(180); servosAbertos[0] = true; }
        if (alarmes[i].servo2) { servo2.write(180); servosAbertos[1] = true; }
        if (alarmes[i].servo3) { servo3.write(180); servosAbertos[2] = true; }
        
        alarmes[i].ativo = false;
        salvarAlarmes();
        
        if (clientConnected) {
          client.println("ALARME:" + String(alarmes[i].id));
        }
      }
    }
  }
}

void verificarFechamento() {
  int button = digitalRead(BUTTON1_PIN);
  
  if (button != lastButtonState) {
    lastDebounce = millis();
  }
  
  if ((millis() - lastDebounce) > debounceDelay) {
    if (button == HIGH && lastButtonState == LOW) {
      bool todosFechados = true;
      
      for (int i = 0; i < 3; i++) {
        if (servosAbertos[i]) {
          int ldr;
          switch(i) {
            case 0: ldr = analogRead(LDR1_PIN); break;
            case 1: ldr = analogRead(LDR2_PIN); break;
            case 2: ldr = analogRead(LDR3_PIN); break;
          }
          
          if (ldr < 2000) {
            switch(i) {
              case 0: servo1.write(0); break;
              case 1: servo2.write(0); break;
              case 2: servo3.write(0); break;
            }
            servosAbertos[i] = false;
          }
        }
        if (servosAbertos[i]) todosFechados = false;
      }
      
      if (todosFechados && alarmeAtivoId != -1) {
        adicionarHistorico(alarmeAtivoId, true);
        alarmeAtivoId = -1;
      }
    }
    lastButtonState = button;
  }
}

void gerenciarBuzzer() {
  if (buzzerAtivo && (millis() - buzzerInicio) > BUZZER_DURACAO) {
    digitalWrite(BUZZER_PIN, LOW);
    buzzerAtivo = false;
    
    if (alarmeAtivoId != -1) {
      adicionarHistorico(alarmeAtivoId, false);
      alarmeAtivoId = -1;
    }
  }
  
  bool todosFechados = true;
  for (int i = 0; i < 3; i++) {
    if (servosAbertos[i]) todosFechados = false;
  }
  
  if (todosFechados && buzzerAtivo) {
    digitalWrite(BUZZER_PIN, LOW);
    buzzerAtivo = false;
  }
}

void salvarAlarmes() {
  int addr = 0;
  EEPROM.put(addr, numAlarmes);
  addr += sizeof(int);
  EEPROM.put(addr, proximoId);
  addr += sizeof(int);
  
  for (int i = 0; i < numAlarmes; i++) {
    EEPROM.put(addr, alarmes[i]);
    addr += sizeof(Alarme);
  }
  EEPROM.commit();
}

void carregarAlarmes() {
  int addr = 0;
  EEPROM.get(addr, numAlarmes);
  addr += sizeof(int);
  EEPROM.get(addr, proximoId);
  addr += sizeof(int);
  
  if (numAlarmes > MAX_ALARMES || numAlarmes < 0) {
    numAlarmes = 0;
    proximoId = 1;
    return;
  }
  
  for (int i = 0; i < numAlarmes; i++) {
    EEPROM.get(addr, alarmes[i]);
    addr += sizeof(Alarme);
  }
}

void salvarHistorico() {
  int addr = 512;
  EEPROM.put(addr, numHistorico);
  addr += sizeof(int);
  
  for (int i = 0; i < numHistorico; i++) {
    EEPROM.put(addr, historico[i]);
    addr += sizeof(Historico);
  }
  EEPROM.commit();
}

void carregarHistorico() {
  int addr = 512;
  EEPROM.get(addr, numHistorico);
  addr += sizeof(int);
  
  if (numHistorico > MAX_HISTORICO || numHistorico < 0) {
    numHistorico = 0;
    return;
  }
  
  for (int i = 0; i < numHistorico; i++) {
    EEPROM.get(addr, historico[i]);
    addr += sizeof(Historico);
  }
}