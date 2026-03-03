namespace Esp32Medication.Models;

public class Alarm
{
    public int Id { get; set; } // ID gerado pelo ESP32
    public TimeSpan Time { get; set; }
    public string Compartment { get; set; } = string.Empty; // "1,2,3"
}

/*

Serial.println("  A/HH:mm/S1,S2,S3* - Criar alarme (ex: A/14:30/1,0,1*)");
Serial.println("  A/HH:mm/S1,S2*    - Criar alarme (ex: A/14:30/1,1*)");
Serial.println("  A/HH:mm/S1*       - Criar alarme (ex: A/14:30/1*)");
Serial.println("  H/[dd/MM/yyyy][HH:mm]*          - Atualizar data");
Serial.println("  B*                - Listar alarmes");
Serial.println("  C*                - Acionar buzzer manualmente");
Serial.println("  D[id]*            - Eliminar alarme por id");
Serial.println("  E*                - Apagar todos os alarmes");
Serial.println("  F*                - Histórico de alarmes que já foram usados");
Serial.println("  LDR1*             - Ler LDR1");
Serial.println("  LDR2*             - Ler LDR2");
Serial.println("  LDR3*             - Ler LDR3");
Serial.println("  LDR*              - Ler todos LDRs");
Serial.println("  BT1*              - Ler estado do botão");
Serial.println("  PRES*             - Ler sensor de presença");
Serial.println("  S1:angulo*        - Controlar servo 1");
Serial.println("  S2:angulo*        - Controlar servo 2");
Serial.println("  S3:angulo*        - Controlar servo 3");
 
*/