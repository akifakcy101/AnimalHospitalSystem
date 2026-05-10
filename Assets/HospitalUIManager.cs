using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Stopwatch = System.Diagnostics.Stopwatch;

public class HospitalUIManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject mainMenuPanel;
    public GameObject patientRegisterPanel;
    public GameObject waitingRoomPanel;
    public GameObject treatmentPanel;
    public GameObject paymentDischargePanel;
    public GameObject performancePanel;

    [Header("Patient Register UI")]
    public TMP_InputField patientNameInput;
    public TMP_Dropdown animalTypeDropdown;
    public TMP_Dropdown priorityDropdown;
    public TMP_InputField hourInput;
    public TMP_InputField minuteInput;
    public TMP_Text registerInfoText;

    [Header("Waiting Room UI")]
    public TMP_Text waitingCountText;
    public Transform waitingTableContent;

    [Header("Search UI")]
    public TMP_InputField searchNameInput;
    public TMP_Text searchResultText;

    [Header("Priority Update UI")]
    public TMP_InputField updateNameInput;
    public TMP_Dropdown newPriorityDropdown;
    public TMP_Text updateResultText;

    [Header("Treatment UI")]
    public TMP_Text treatmentInfoText;

    [Header("Payment / Discharge UI")]
    public TMP_Text paymentInfoText;
    public Transform paymentQueueTableContent;
    public Transform archiveTableContent;

    [Header("Performance UI")]
    public Transform performanceTableContent;

    private const int BufferSize = 512;

    private class TestPatient
    {
        public string Name;
        public int Priority;
        public int Hour;
        public int Minute;

        public TestPatient(string name, int priority, int hour, int minute)
        {
            Name = name;
            Priority = priority;
            Hour = hour;
            Minute = minute;
        }
    }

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
    private static extern int GetPaymentPatientCount();

    [DllImport("HospitalSystem")]
    private static extern int GetPaymentPatientInfo(
        int index,
        StringBuilder buffer,
        int bufferSize
    );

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

    [DllImport("HospitalSystem")]
    private static extern int SearchPatientByName(
        string name,
        StringBuilder buffer,
        int bufferSize
    );

    [DllImport("HospitalSystem")]
    private static extern int UpdatePatientPriority(
        string name,
        int newPriority,
        StringBuilder buffer,
        int bufferSize
    );

    private void Start()
    {
        InitSystem();
        ShowMainMenu();
    }

    private void ShowOnly(GameObject targetPanel)
    {
        mainMenuPanel.SetActive(false);
        patientRegisterPanel.SetActive(false);
        waitingRoomPanel.SetActive(false);
        treatmentPanel.SetActive(false);
        paymentDischargePanel.SetActive(false);
        performancePanel.SetActive(false);

        targetPanel.SetActive(true);
    }

    public void ShowMainMenu()
    {
        ShowOnly(mainMenuPanel);
    }

    public void ShowPatientRegister()
    {
        ShowOnly(patientRegisterPanel);
    }

    public void ShowWaitingRoom()
    {
        ShowOnly(waitingRoomPanel);
        RefreshWaitingRoom();
    }

    public void ShowTreatment()
    {
        ShowOnly(treatmentPanel);
    }

    public void ShowPaymentDischarge()
    {
        ShowOnly(paymentDischargePanel);
        RefreshPaymentAndArchive();
    }

    public void ShowPerformancePanel()
    {
        ShowOnly(performancePanel);
    }

    public void RegisterPatientFromUI()
    {
        string patientName = patientNameInput.text;

        if (string.IsNullOrWhiteSpace(patientName))
        {
            registerInfoText.text = "Hasta adı boş olamaz.";
            return;
        }

        if (!int.TryParse(hourInput.text, out int hour))
        {
            registerInfoText.text = "Saat sayısal olmalı.";
            return;
        }

        if (!int.TryParse(minuteInput.text, out int minute))
        {
            registerInfoText.text = "Dakika sayısal olmalı.";
            return;
        }

        int animalType = animalTypeDropdown.value;
        int priority = priorityDropdown.value;

        int result = RegisterPatient(patientName, priority, animalType, hour, minute);

        if (result == 1)
        {
            registerInfoText.text = "Hasta başarıyla bekleme salonuna eklendi.";

            patientNameInput.text = "";
            hourInput.text = "";
            minuteInput.text = "";

            RefreshWaitingRoom();
        }
        else
        {
            registerInfoText.text = "Hasta kaydedilemedi. Bilgileri kontrol et.";
        }
    }

    private void ClearWaitingTable()
    {
        if (waitingTableContent == null)
        {
            return;
        }

        foreach (Transform child in waitingTableContent)
        {
            Destroy(child.gameObject);
        }
    }

    private void AddWaitingTableRow(string[] cells, bool isHeader = false)
    {
        if (waitingTableContent == null)
        {
            return;
        }

        GameObject rowObject = new GameObject(isHeader ? "WaitingHeaderRow" : "WaitingDataRow");
        rowObject.transform.SetParent(waitingTableContent, false);

        Image rowImage = rowObject.AddComponent<Image>();

        if (isHeader)
        {
            rowImage.color = new Color(0.18f, 0.22f, 0.30f, 0.95f);
        }
        else
        {
            rowImage.color = new Color(1f, 1f, 1f, 0.10f);
        }

        HorizontalLayoutGroup rowLayout = rowObject.AddComponent<HorizontalLayoutGroup>();
        rowLayout.childAlignment = TextAnchor.MiddleLeft;
        rowLayout.spacing = 6;
        rowLayout.padding = new RectOffset(8, 8, 6, 6);
        rowLayout.childControlWidth = false;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;

        LayoutElement rowLayoutElement = rowObject.AddComponent<LayoutElement>();
        rowLayoutElement.preferredHeight = isHeader ? 48 : 42;
        rowLayoutElement.preferredWidth = 950;

        float[] widths = new float[]
        {
        120f,
        90f,
        130f,
        90f,
        170f
        };

        for (int i = 0; i < cells.Length; i++)
        {
            GameObject cellObject = new GameObject("Cell_" + i);
            cellObject.transform.SetParent(rowObject.transform, false);

            LayoutElement cellLayoutElement = cellObject.AddComponent<LayoutElement>();
            cellLayoutElement.preferredWidth = widths[i];
            cellLayoutElement.minWidth = widths[i];

            TextMeshProUGUI cellText = cellObject.AddComponent<TextMeshProUGUI>();
            cellText.text = cells[i];
            cellText.fontSize = isHeader ? 21 : 20;
            cellText.color = Color.white;
            cellText.alignment = TextAlignmentOptions.MidlineLeft;
            cellText.textWrappingMode = TextWrappingModes.NoWrap;

            if (isHeader)
            {
                cellText.fontStyle = FontStyles.Bold;
            }
        }
    }

    private string[] ParsePatientInfoForTable(string info)
    {
        // C tarafindan gelen format:
        // Pamuk | Tur: Kedi | Oncelik: KIRMIZI | Saat: 14:15 | Doktor: Atanmadi

        string[] parts = info.Split('|');

        if (parts.Length < 5)
        {
            return new string[]
            {
                info,
                "",
                "",
                "",
                ""
            };
        }

        string name = parts[0].Trim();
        string type = parts[1].Replace("Tur:", "").Trim();
        string priority = parts[2].Replace("Oncelik:", "").Trim();
        string time = parts[3].Replace("Saat:", "").Trim();
        string doctor = parts[4].Replace("Doktor:", "").Trim();

        return new string[]
        {
            name,
            type,
            priority,
            time,
            doctor
        };
    }

    private string FormatSearchResult(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return "Sonuç bulunamadı.";
        }

        if (!raw.StartsWith("Bulundu"))
        {
            return raw;
        }

        // Beklenen örnek:
        // Bulundu - Konum: Bekleme Salonu | Karabas | Tur: Kopek | Oncelik: SARI | Saat: 13:22 | Doktor: Atanmadi

        string[] parts = raw.Split('|');

        string firstPart = parts[0].Trim();
        string location = "";

        if (firstPart.Contains("Konum:"))
        {
            int index = firstPart.IndexOf("Konum:");
            location = firstPart.Substring(index + "Konum:".Length).Trim();
        }

        string name = parts.Length > 1 ? parts[1].Trim() : "";
        string type = parts.Length > 2 ? parts[2].Replace("Tur:", "").Trim() : "";
        string priority = parts.Length > 3 ? parts[3].Replace("Oncelik:", "").Trim() : "";
        string time = parts.Length > 4 ? parts[4].Replace("Saat:", "").Trim() : "";
        string doctor = parts.Length > 5 ? parts[5].Replace("Doktor:", "").Trim() : "";

        return
            "Hasta Bulundu\n" +
            "Konum: " + location + "\n" +
            "Hasta Adı: " + name + "\n" +
            "Tür: " + type + "\n" +
            "Öncelik: " + priority + "\n" +
            "Saat: " + time + "\n" +
            "Doktor: " + doctor;
    }

    private string FormatUpdateResult(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return "Güncelleme sonucu alınamadı.";
        }

        // Beklenen örnek:
        // Karabas isimli hastanin onceligi SARI -> KIRMIZI olarak guncellendi. Priority Queue yeniden duzenlendi.

        Match match = Regex.Match(
            raw,
            @"^(.*?) isimli hastanin onceligi (.*?) -> (.*?) olarak guncellendi",
            RegexOptions.IgnoreCase
        );

        if (!match.Success)
        {
            return raw;
        }

        string patientName = match.Groups[1].Value.Trim();
        string oldPriority = match.Groups[2].Value.Trim();
        string newPriority = match.Groups[3].Value.Trim();

        return
            "Öncelik Güncellendi\n" +
            "Hasta Adı: " + patientName + "\n" +
            "Eski Öncelik: " + oldPriority + "\n" +
            "Yeni Öncelik: " + newPriority;
    }

    public void RefreshWaitingRoom()
    {
        int count = GetWaitingPatientCount();

        waitingCountText.text = "Bekleyen hasta sayısı: " + count;

        ClearWaitingTable();

        AddWaitingTableRow(
            new string[]
            {
            "Hasta Adı",
            "Tür",
            "Öncelik",
            "Saat",
            "Doktor"
            },
            true
        );

        if (count == 0)
        {
            AddWaitingTableRow(
                new string[]
                {
                "Hasta yok",
                "",
                "",
                "",
                ""
                }
            );

            return;
        }

        for (int i = 0; i < count; i++)
        {
            StringBuilder buffer = new StringBuilder(BufferSize);
            GetWaitingPatientInfo(i, buffer, BufferSize);

            string[] rowCells = ParsePatientInfoForTable(buffer.ToString());

            AddWaitingTableRow(rowCells);
        }
    }

    public void SearchPatientFromUI()
    {
        string patientName = searchNameInput.text;

        if (string.IsNullOrWhiteSpace(patientName))
        {
            searchResultText.text = "Aranacak hasta adı boş olamaz.";
            return;
        }

        StringBuilder buffer = new StringBuilder(BufferSize);

        SearchPatientByName(patientName, buffer, BufferSize);

        searchResultText.text = FormatSearchResult(buffer.ToString());
    }

    public void UpdatePatientPriorityFromUI()
    {
        string patientName = updateNameInput.text;

        if (string.IsNullOrWhiteSpace(patientName))
        {
            updateResultText.text = "Güncellenecek hasta adı boş olamaz.";
            return;
        }

        int newPriority = newPriorityDropdown.value;

        StringBuilder buffer = new StringBuilder(BufferSize);

        UpdatePatientPriority(patientName, newPriority, buffer, BufferSize);

        updateResultText.text = FormatUpdateResult(buffer.ToString());

        RefreshWaitingRoom();
    }

    public void CallNextPatientFromUI()
    {
        StringBuilder buffer = new StringBuilder(BufferSize);

        int result = CallNextPatient(buffer, BufferSize);

        if (result == 0)
        {
            string warningMessage = buffer.ToString();

            if (string.IsNullOrWhiteSpace(treatmentInfoText.text))
            {
                treatmentInfoText.text = "Uyarı: " + warningMessage;
            }
            else
            {
                int warningIndex = treatmentInfoText.text.IndexOf("\n\nUyarı:");

                if (warningIndex >= 0)
                {
                    treatmentInfoText.text = treatmentInfoText.text.Substring(0, warningIndex);
                }

                treatmentInfoText.text += "\n\nUyarı: " + warningMessage;
            }

            return;
        }

        treatmentInfoText.text = FormatTreatmentResult(buffer.ToString(), false);

        RefreshWaitingRoom();
    }

    public void SendCurrentPatientToPaymentFromUI()
    {
        int result = SendCurrentPatientToPayment();

        if (result == 1)
        {
            string currentText = treatmentInfoText.text;

            int warningIndex = currentText.IndexOf("\n\nUyarı:");
            if (warningIndex >= 0)
            {
                currentText = currentText.Substring(0, warningIndex);
            }

            if (!string.IsNullOrWhiteSpace(currentText) && currentText.Contains("Hasta Adı:"))
            {
                treatmentInfoText.text = currentText.Replace(
                    "Durum: Tedavi bekliyor",
                    "Durum: Ödeme sırasına gönderildi"
                );
            }
            else
            {
                treatmentInfoText.text = "Tedavi tamamlandı.\nHasta ödeme sırasına gönderildi.";
            }
        }
        else
        {
            if (string.IsNullOrWhiteSpace(treatmentInfoText.text))
            {
                treatmentInfoText.text = "Uyarı: Ödeme sırasına gönderilecek hasta yok.";
            }
            else
            {
                int warningIndex = treatmentInfoText.text.IndexOf("\n\nUyarı:");

                if (warningIndex >= 0)
                {
                    treatmentInfoText.text = treatmentInfoText.text.Substring(0, warningIndex);
                }

                treatmentInfoText.text += "\n\nUyarı: Ödeme sırasına gönderilecek hasta yok.";
            }
        }
    }

    private void ClearTable(Transform tableContent)
    {
        if (tableContent == null)
        {
            return;
        }

        for (int i = tableContent.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(tableContent.GetChild(i).gameObject);
        }

        RectTransform contentRect = tableContent.GetComponent<RectTransform>();

        if (contentRect != null)
        {
            contentRect.anchorMin = new Vector2(0, 1);
            contentRect.anchorMax = new Vector2(0, 1);
            contentRect.pivot = new Vector2(0, 1);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(950f, 0f);
        }
    }

    /*private void AddPaymentArchiveRow(Transform tableContent, string[] cells, bool isHeader = false)
    {
        if (tableContent == null)
        {
            return;
        }

        GameObject rowObject = new GameObject(isHeader ? "HeaderRow" : "DataRow");
        rowObject.transform.SetParent(tableContent, false);

        Image rowImage = rowObject.AddComponent<Image>();

        if (isHeader)
        {
            rowImage.color = new Color(0.18f, 0.22f, 0.30f, 0.95f);
        }
        else
        {
            rowImage.color = new Color(1f, 1f, 1f, 0.10f);
        }

        HorizontalLayoutGroup rowLayout = rowObject.AddComponent<HorizontalLayoutGroup>();
        rowLayout.childAlignment = TextAnchor.MiddleLeft;
        rowLayout.spacing = 8;
        rowLayout.padding = new RectOffset(10, 10, 5, 5);
        rowLayout.childControlWidth = false;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;

        LayoutElement rowLayoutElement = rowObject.AddComponent<LayoutElement>();
        rowLayoutElement.minWidth = 900;
        rowLayoutElement.preferredWidth = 900;
        rowLayoutElement.flexibleWidth = 0;
        rowLayoutElement.minHeight = isHeader ? 44 : 40;
        rowLayoutElement.preferredHeight = isHeader ? 44 : 40;
        rowLayoutElement.flexibleHeight = 0;

        float[] widths = new float[]
        {
        170f, // Hasta
        110f, // Tür
        150f, // Öncelik
        110f, // Saat
        260f  // Doktor
        };

        for (int i = 0; i < cells.Length; i++)
        {
            GameObject cellObject = new GameObject("Cell_" + i);
            cellObject.transform.SetParent(rowObject.transform, false);

            LayoutElement cellLayoutElement = cellObject.AddComponent<LayoutElement>();
            cellLayoutElement.minWidth = widths[i];
            cellLayoutElement.preferredWidth = widths[i];
            cellLayoutElement.flexibleWidth = 0;

            TextMeshProUGUI cellText = cellObject.AddComponent<TextMeshProUGUI>();
            cellText.text = cells[i];
            cellText.fontSize = isHeader ? 21 : 20;
            cellText.color = Color.white;
            cellText.alignment = TextAlignmentOptions.MidlineLeft;
            cellText.textWrappingMode = TextWrappingModes.NoWrap;

            if (isHeader)
            {
                cellText.fontStyle = FontStyles.Bold;
            }
        }
    }*/

    private void AddWaitingTableRowToContent(Transform targetContent, string[] cells, bool isHeader = false)
    {
        if (targetContent == null)
        {
            return;
        }

        float rowWidth = 950f;
        float rowHeight = isHeader ? 48f : 42f;

        GameObject rowObject = new GameObject(isHeader ? "HeaderRow" : "DataRow");
        rowObject.transform.SetParent(targetContent, false);

        RectTransform rowRect = rowObject.AddComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0, 1);
        rowRect.anchorMax = new Vector2(0, 1);
        rowRect.pivot = new Vector2(0, 1);
        rowRect.sizeDelta = new Vector2(rowWidth, rowHeight);

        Image rowImage = rowObject.AddComponent<Image>();

        if (isHeader)
        {
            rowImage.color = new Color(0.18f, 0.22f, 0.30f, 0.95f);
        }
        else
        {
            rowImage.color = new Color(1f, 1f, 1f, 0.10f);
        }

        HorizontalLayoutGroup rowLayout = rowObject.AddComponent<HorizontalLayoutGroup>();
        rowLayout.childAlignment = TextAnchor.MiddleLeft;
        rowLayout.spacing = 6;
        rowLayout.padding = new RectOffset(8, 8, 6, 6);
        rowLayout.childControlWidth = true;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;

        LayoutElement rowLayoutElement = rowObject.AddComponent<LayoutElement>();
        rowLayoutElement.minWidth = rowWidth;
        rowLayoutElement.preferredWidth = rowWidth;
        rowLayoutElement.flexibleWidth = 0;
        rowLayoutElement.minHeight = rowHeight;
        rowLayoutElement.preferredHeight = rowHeight;
        rowLayoutElement.flexibleHeight = 0;

        float[] widths = new float[]
        {
        150f, // Hasta Adı
        100f, // Tür
        140f, // Öncelik
        100f, // Saat
        220f  // Doktor
        };

        for (int i = 0; i < cells.Length; i++)
        {
            GameObject cellObject = new GameObject("Cell_" + i);
            cellObject.transform.SetParent(rowObject.transform, false);

            RectTransform cellRect = cellObject.AddComponent<RectTransform>();
            cellRect.sizeDelta = new Vector2(widths[i], rowHeight);

            LayoutElement cellLayoutElement = cellObject.AddComponent<LayoutElement>();
            cellLayoutElement.minWidth = widths[i];
            cellLayoutElement.preferredWidth = widths[i];
            cellLayoutElement.flexibleWidth = 0;

            TextMeshProUGUI cellText = cellObject.AddComponent<TextMeshProUGUI>();
            cellText.text = cells[i];
            cellText.fontSize = isHeader ? 21 : 20;
            cellText.color = Color.white;
            cellText.alignment = TextAlignmentOptions.MidlineLeft;
            cellText.textWrappingMode = TextWrappingModes.NoWrap;

            if (isHeader)
            {
                cellText.fontStyle = FontStyles.Bold;
            }
        }
    }

    public void RefreshPaymentAndArchive()
    {
        RefreshPaymentQueue();
        RefreshArchive();
    }

    private void RefreshPaymentQueue()
    {
        int count = GetPaymentPatientCount();

        ClearTable(paymentQueueTableContent);

        AddWaitingTableRowToContent(
            paymentQueueTableContent,
            new string[]
            {
            "Hasta Adı",
            "Tür",
            "Öncelik",
            "Saat",
            "Doktor"
            },
            true
        );

        if (count == 0)
        {
            AddWaitingTableRowToContent(
                paymentQueueTableContent,
                new string[]
                {
                "Hasta yok",
                "",
                "",
                "",
                ""
                }
            );

            return;
        }

        for (int i = 0; i < count; i++)
        {
            StringBuilder buffer = new StringBuilder(BufferSize);
            GetPaymentPatientInfo(i, buffer, BufferSize);

            string[] rowCells = ParsePatientInfoForTable(buffer.ToString());

            AddWaitingTableRowToContent(paymentQueueTableContent, rowCells);
        }
    }

    private void RefreshArchive()
    {
        int count = GetArchivePatientCount();

        ClearTable(archiveTableContent);

        AddWaitingTableRowToContent(
            archiveTableContent,
            new string[]
            {
            "Hasta Adı",
            "Tür",
            "Öncelik",
            "Saat",
            "Doktor"
            },
            true
        );

        if (count == 0)
        {
            AddWaitingTableRowToContent(
                archiveTableContent,
                new string[]
                {
                "Arşiv boş",
                "",
                "",
                "",
                ""
                }
            );

            return;
        }

        for (int i = 0; i < count; i++)
        {
            StringBuilder buffer = new StringBuilder(BufferSize);
            GetArchivePatientInfo(i, buffer, BufferSize);

            string[] rowCells = ParsePatientInfoForTable(buffer.ToString());

            AddWaitingTableRowToContent(archiveTableContent, rowCells);
        }
    }

    public void PayAndDischargeFromUI()
    {
        StringBuilder buffer = new StringBuilder(BufferSize);

        int result = PayAndDischarge(buffer, BufferSize);

        if (result == 1)
        {
            paymentInfoText.text = "Taburcu işlemi tamamlandı.\n" + buffer.ToString();
        }
        else
        {
            paymentInfoText.text = "Uyarı:\n" + buffer.ToString();
        }

        RefreshPaymentAndArchive();
    }

    private void ClearPerformanceTable()
    {
        if (performanceTableContent == null)
        {
            Debug.LogWarning("PerformanceTableContent bağlanmamış.");
            return;
        }

        foreach (Transform child in performanceTableContent)
        {
            Destroy(child.gameObject);
        }
    }

    private void AddTableTitle(string title, string subtitle = "")
    {
        if (performanceTableContent == null)
        {
            Debug.LogWarning("PerformanceTableContent bağlanmamış.");
            return;
        }

        GameObject titleObject = new GameObject("TableTitle");
        titleObject.transform.SetParent(performanceTableContent, false);

        TextMeshProUGUI titleText = titleObject.AddComponent<TextMeshProUGUI>();

        titleText.text = string.IsNullOrEmpty(subtitle)
            ? title
            : title + "\n" + subtitle;

        titleText.fontSize = 34;
        titleText.color = Color.white;
        titleText.fontStyle = FontStyles.Bold;
        titleText.alignment = TextAlignmentOptions.Left;
        titleText.textWrappingMode = TextWrappingModes.Normal;

        LayoutElement layoutElement = titleObject.AddComponent<LayoutElement>();
        layoutElement.preferredHeight = string.IsNullOrEmpty(subtitle) ? 65 : 105;
        layoutElement.preferredWidth = 1250;
    }

    private void AddTableRow(string[] cells, bool isHeader = false)
    {
        if (performanceTableContent == null)
        {
            Debug.LogWarning("PerformanceTableContent bağlanmamış.");
            return;
        }

        GameObject rowObject = new GameObject(isHeader ? "HeaderRow" : "DataRow");
        rowObject.transform.SetParent(performanceTableContent, false);

        Image rowImage = rowObject.AddComponent<Image>();

        if (isHeader)
        {
            rowImage.color = new Color(0.18f, 0.22f, 0.30f, 0.95f);
        }
        else
        {
            rowImage.color = new Color(1f, 1f, 1f, 0.10f);
        }

        HorizontalLayoutGroup rowLayout = rowObject.AddComponent<HorizontalLayoutGroup>();
        rowLayout.childAlignment = TextAnchor.MiddleLeft;
        rowLayout.spacing = 20;
        rowLayout.padding = new RectOffset(20, 20, 9, 9);
        rowLayout.childControlWidth = false;
        rowLayout.childControlHeight = true;
        rowLayout.childForceExpandWidth = false;
        rowLayout.childForceExpandHeight = false;

        LayoutElement rowLayoutElement = rowObject.AddComponent<LayoutElement>();
        rowLayoutElement.preferredHeight = isHeader ? 68 : 58;
        rowLayoutElement.preferredWidth = cells.Length == 5 ? 1220 : 920;

        float[] widths;

        if (cells.Length == 5)
        {
            widths = new float[] { 200f, 210f, 210f, 210f, 250f };
        }
        else if (cells.Length == 3)
        {
            widths = new float[] { 220f, 320f, 320f };
        }
        else
        {
            widths = new float[cells.Length];

            for (int i = 0; i < widths.Length; i++)
            {
                widths[i] = 210f;
            }
        }

        for (int i = 0; i < cells.Length; i++)
        {
            GameObject cellObject = new GameObject("Cell_" + i);
            cellObject.transform.SetParent(rowObject.transform, false);

            LayoutElement cellLayoutElement = cellObject.AddComponent<LayoutElement>();
            cellLayoutElement.preferredWidth = widths[i];
            cellLayoutElement.minWidth = widths[i];

            TextMeshProUGUI cellText = cellObject.AddComponent<TextMeshProUGUI>();
            cellText.text = cells[i];
            cellText.fontSize = isHeader ? 29 : 27;
            cellText.color = Color.white;
            cellText.alignment = TextAlignmentOptions.MidlineLeft;
            cellText.textWrappingMode = TextWrappingModes.NoWrap;

            if (isHeader)
            {
                cellText.fontStyle = FontStyles.Bold;
            }
        }
    }

    public void RunPerformanceTestFromUI()
    {
        int[] dataSizes = { 10, 100, 1000, 10000 };

        ClearPerformanceTable();

        AddTableTitle(
            "PERFORMANS TESTİ",
            "Ölçümler Unity tarafından Stopwatch ile alınmıştır."
        );

        AddTableRow(
            new string[]
            {
                "Hasta Sayısı",
                "Ekleme(ms)",
                "Çağırma(ms)",
                "Arama(ms)",
                "Güncelleme(ms)"
            },
            true
        );

        foreach (int size in dataSizes)
        {
            InitSystem();

            Stopwatch sw = new Stopwatch();

            sw.Start();

            for (int i = 0; i < size; i++)
            {
                string name = "Hasta" + i;

                int priority = i % 3;
                int animalType = i % 3;
                int hour = i % 24;
                int minute = i % 60;

                RegisterPatient(name, priority, animalType, hour, minute);
            }

            sw.Stop();
            double insertTime = sw.Elapsed.TotalMilliseconds;

            sw.Reset();
            sw.Start();

            StringBuilder callBuffer = new StringBuilder(BufferSize);
            CallNextPatient(callBuffer, BufferSize);

            sw.Stop();
            double callTime = sw.Elapsed.TotalMilliseconds;

            sw.Reset();
            sw.Start();

            StringBuilder searchBuffer = new StringBuilder(BufferSize);
            SearchPatientByName("Hasta" + (size - 1), searchBuffer, BufferSize);

            sw.Stop();
            double searchTime = sw.Elapsed.TotalMilliseconds;

            sw.Reset();
            sw.Start();

            StringBuilder updateBuffer = new StringBuilder(BufferSize);
            UpdatePatientPriority("Hasta" + (size / 2), 2, updateBuffer, BufferSize);

            sw.Stop();
            double updateTime = sw.Elapsed.TotalMilliseconds;

            AddTableRow(
                new string[]
                {
                    size.ToString(),
                    insertTime.ToString("F4"),
                    callTime.ToString("F4"),
                    searchTime.ToString("F4"),
                    updateTime.ToString("F4")
                }
            );
        }

        InitSystem();
    }

    private int FindBestPatientIndexInArray(List<TestPatient> patients)
    {
        if (patients.Count == 0)
        {
            return -1;
        }

        int bestIndex = 0;

        for (int i = 1; i < patients.Count; i++)
        {
            TestPatient current = patients[i];
            TestPatient best = patients[bestIndex];

            bool currentHasHigherPriority = current.Priority > best.Priority;

            bool samePriorityButEarlier =
                current.Priority == best.Priority &&
                (
                    current.Hour < best.Hour ||
                    (current.Hour == best.Hour && current.Minute < best.Minute)
                );

            if (currentHasHigherPriority || samePriorityButEarlier)
            {
                bestIndex = i;
            }
        }

        return bestIndex;
    }

    public void RunComparisonTestFromUI()
    {
        int[] dataSizes = { 10, 100, 1000, 10000 };

        ClearPerformanceTable();

        AddTableTitle(
            "VERİ YAPISI KARŞILAŞTIRMA TESTİ",
            "Problem: En öncelikli hastayı bulup çağırma"
        );

        AddTableRow(
            new string[]
            {
                "Hasta Sayısı",
                "Priority Queue",
                "Normal Array"
            },
            true
        );

        foreach (int size in dataSizes)
        {
            InitSystem();

            for (int i = 0; i < size; i++)
            {
                string name = "Hasta" + i;

                int priority = i % 3;
                int animalType = i % 3;
                int hour = i % 24;
                int minute = i % 60;

                RegisterPatient(name, priority, animalType, hour, minute);
            }

            Stopwatch sw = new Stopwatch();

            StringBuilder callBuffer = new StringBuilder(BufferSize);

            sw.Start();
            CallNextPatient(callBuffer, BufferSize);
            sw.Stop();

            double priorityQueueCallTime = sw.Elapsed.TotalMilliseconds;

            List<TestPatient> arrayPatients = new List<TestPatient>();

            for (int i = 0; i < size; i++)
            {
                string name = "Hasta" + i;

                int priority = i % 3;
                int hour = i % 24;
                int minute = i % 60;

                arrayPatients.Add(new TestPatient(name, priority, hour, minute));
            }

            sw.Reset();
            sw.Start();

            int bestIndex = FindBestPatientIndexInArray(arrayPatients);

            if (bestIndex != -1)
            {
                arrayPatients.RemoveAt(bestIndex);
            }

            sw.Stop();

            double arraySearchTime = sw.Elapsed.TotalMilliseconds;

            AddTableRow(
                new string[]
                {
                    size.ToString(),
                    priorityQueueCallTime.ToString("F4") + " ms",
                    arraySearchTime.ToString("F4") + " ms"
                }
            );
        }

        InitSystem();
    }

    private string FormatTreatmentResult(string raw, bool sentToPayment = false)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return "Bilgi bulunamadı.";
        }

        if (raw.Contains("Bekleme salonunda hasta yok"))
        {
            return "Çağrılacak hasta yok.\n\nBekleme salonunda hasta bulunmuyor.";
        }

        // Beklenen örnek:
        // Cagrilan Hasta: Mavis | Tur: Kus | Oncelik: SARI | Saat: 18:00 | Doktor: Dr. Bilge

        string[] parts = raw.Split('|');

        string name = "";
        string type = "";
        string priority = "";
        string time = "";
        string doctor = "";

        if (parts.Length > 0)
            name = parts[0].Replace("Cagrilan Hasta:", "").Trim();

        if (parts.Length > 1)
            type = parts[1].Replace("Tur:", "").Trim();

        if (parts.Length > 2)
            priority = parts[2].Replace("Oncelik:", "").Trim();

        if (parts.Length > 3)
            time = parts[3].Replace("Saat:", "").Trim();

        if (parts.Length > 4)
            doctor = parts[4].Replace("Doktor:", "").Trim();

        string status = sentToPayment ? "Ödeme sırasına gönderildi" : "Tedavi bekliyor";

        return
            "Çağrılan Hasta\n\n" +
            "Hasta Adı: " + name + "\n" +
            "Tür: " + type + "\n" +
            "Öncelik: " + priority + "\n" +
            "Saat: " + time + "\n" +
            "Doktor: " + doctor + "\n" +
            "Durum: " + status;
    }

    public void ExitApplication()
    {
        Application.Quit();
    }
}