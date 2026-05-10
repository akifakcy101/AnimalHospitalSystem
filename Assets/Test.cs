using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

public class HospitalNativeTest : MonoBehaviour
{
    [DllImport("HospitalSystem")]
    private static extern void InitSystem();

    [DllImport("HospitalSystem")]
    private static extern int RegisterPatient(
        string name,
        int priority,
        int animalType,
        int hour,
        int minute
    );

    [DllImport("HospitalSystem")]
    private static extern int GetWaitingPatientCount();

    [DllImport("HospitalSystem")]
    private static extern int GetWaitingPatientInfo(
        int index,
        StringBuilder buffer,
        int bufferSize
    );

    [DllImport("HospitalSystem")]
    private static extern int CallNextPatient(
        StringBuilder buffer,
        int bufferSize
    );

    [DllImport("HospitalSystem")]
    private static extern int SendCurrentPatientToPayment();

    [DllImport("HospitalSystem")]
    private static extern int PayAndDischarge(
        StringBuilder buffer,
        int bufferSize
    );

    [DllImport("HospitalSystem")]
    private static extern int GetArchivePatientCount();

    [DllImport("HospitalSystem")]
    private static extern int GetArchivePatientInfo(
        int index,
        StringBuilder buffer,
        int bufferSize
    );

    private const int BufferSize = 512;

    void Start()
    {
        Debug.Log("Sistem baslatiliyor...");
        InitSystem();

        RegisterPatient("Tekir", 0, 1, 14, 30);     // Green, Cat
        RegisterPatient("Karabas", 2, 0, 15, 0);    // Red, Dog
        RegisterPatient("Mavis", 1, 2, 15, 10);     // Yellow, Bird
        RegisterPatient("Pamuk", 2, 1, 14, 15);     // Red, Cat

        Debug.Log("Bekleyen hasta sayisi: " + GetWaitingPatientCount());

        for (int i = 0; i < GetWaitingPatientCount(); i++)
        {
            StringBuilder buffer = new StringBuilder(BufferSize);
            GetWaitingPatientInfo(i, buffer, BufferSize);
            Debug.Log("Bekleme salonu: " + buffer);
        }

        StringBuilder callBuffer = new StringBuilder(BufferSize);
        CallNextPatient(callBuffer, BufferSize);
        Debug.Log(callBuffer.ToString());

        int sent = SendCurrentPatientToPayment();
        Debug.Log("Odeme sirasina gonderildi mi? " + sent);

        StringBuilder payBuffer = new StringBuilder(BufferSize);
        PayAndDischarge(payBuffer, BufferSize);
        Debug.Log(payBuffer.ToString());

        Debug.Log("Arsiv hasta sayisi: " + GetArchivePatientCount());

        for (int i = 0; i < GetArchivePatientCount(); i++)
        {
            StringBuilder archiveBuffer = new StringBuilder(BufferSize);
            GetArchivePatientInfo(i, archiveBuffer, BufferSize);
            Debug.Log("Arsiv: " + archiveBuffer);
        }
    }
}