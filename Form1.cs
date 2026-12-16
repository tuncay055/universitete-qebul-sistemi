using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace UniQebul
{
    public partial class Form1 : Form
    {
        // Bütün abituriyentlər bu siyahıda saxlanılır.
        private readonly List<Abituriyent> abituriyentler = new List<Abituriyent>();

        // Bunlar tədris məqsədli şərti ixtisaslar, keçid balları və plan yerləridir.
        private readonly List<Ixtisas> ixtisaslar = new List<Ixtisas>
        {
            new Ixtisas("Kompüter mühəndisliyi", 500, 2),
            new Ixtisas("İnformasiya texnologiyaları", 450, 2),
            new Ixtisas("İnformasiya təhlükəsizliyi", 520, 1),
            new Ixtisas("Elektrik mühəndisliyi", 350, 2),
            new Ixtisas("İqtisadiyyat", 400, 2),
            new Ixtisas("Menecment", 300, 2)
        };

        private int novbetiId = 1; // Hər abituriyentə fərqli nömrə.
        private bool hazirdir = false; // Form tam yüklənibmi?
        private bool yenilenir = false; // Cədvəl yenilənərkən seçimi oxuma.
        private bool neticelerHazirdir = false; // Qəbul hesablanıbmı?
        private bool bildirisAcik = true; // Sağ bildiriş panelinin vəziyyəti.
        private bool tamEkran = false; // F11 rejiminin vəziyyəti.
        private FormWindowState evvelkiVeziyyet;
        private Rectangle evvelkiOlcu;

        // Passiv elementlər (klik kodu tələb etmir):
        // lblSecilmis: seçilmiş qeyd; lblIxtisasMelumat: bal və plan yeri.
        // lblAbituriyentSay, lblGorunenSay: qeydiyyat və filtr sayları.
        // lblQebulSay, lblImtinaSay, lblGozleyenSay: qəbul statistikası.
        // lblBosYer: qalan plan yerləri; lblNeticeStatus: hesablamanın vəziyyəti.
        // lblBildirisDetay: seçilmiş abituriyentin qərar səbəbi.
        // pnl və lay prefiksli elementlər: Panel və TableLayoutPanel (dizayn).
        // col prefiksli elementlər: DataGridView sütunları (dizayn).

        // Formun dizaynını Designer faylından yükləyir.
        public Form1()
        {
            InitializeComponent();
        }

        // Form açılan zaman kateqoriyaları və nümunə məlumatlarını yükləyir.
        private void Form1_Load(object sender, EventArgs e)
        {
            cmbIxtisas.SelectedIndex = 0;
            cmbAxtarisIxtisas.SelectedIndex = 0;
            cmbNetice.SelectedIndex = 0;

            // Bunlar real abituriyent məlumatları deyil, tədris nümunələridir.
            abituriyentler.Add(new Abituriyent(novbetiId++, "Aylin Məmmədova", 645, ixtisaslar[0].Ad, ""));
            abituriyentler.Add(new Abituriyent(novbetiId++, "Murad Əliyev", 570, ixtisaslar[0].Ad, ""));
            abituriyentler.Add(new Abituriyent(novbetiId++, "Nərmin Həsənova", 530, ixtisaslar[0].Ad, ""));
            abituriyentler.Add(new Abituriyent(novbetiId++, "Rauf İsmayılov", 480, ixtisaslar[1].Ad, ""));
            abituriyentler.Add(new Abituriyent(novbetiId++, "Leyla Quliyeva", 510, ixtisaslar[2].Ad, ""));
            abituriyentler.Add(new Abituriyent(novbetiId++, "Elvin Hüseynov", 425, ixtisaslar[4].Ad, ""));

            hazirdir = true;
            AbituriyentleriGoster(0);
            NeticeleriGoster();
            QeydiyyatFormunuTemizle();
            Status("Sistem hazırdır. F11 — tam ekran.");
        }

        // F11 və ESC – klaviaturadan tam ekran rejimini idarə edir.
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F11 || (keyData == Keys.Escape && tamEkran))
            {
                TamEkraniDeyis();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // Tam ekran düyməsi – F11 ilə eyni funksiyanı yerinə yetirir.
        private void btnTamEkran_Click(object sender, EventArgs e)
        {
            TamEkraniDeyis();
        }

        // ESC və F11 ilə əvvəlki pəncərə ölçüsünə qayıtmağı təmin edir.
        private void TamEkraniDeyis()
        {
            if (!tamEkran)
            {
                evvelkiVeziyyet = WindowState;
                evvelkiOlcu = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
                Rectangle ekran = Screen.FromControl(this).Bounds;
                WindowState = FormWindowState.Normal;
                FormBorderStyle = FormBorderStyle.None;
                Bounds = ekran;
                tamEkran = true;
                btnTamEkran.Text = "Tam ekrandan çıx (F11)";
            }
            else
            {
                FormBorderStyle = FormBorderStyle.Sizable;
                Bounds = evvelkiOlcu;
                WindowState = evvelkiVeziyyet;
                tamEkran = false;
                btnTamEkran.Text = "Tam ekran (F11)";
            }
        }

        // TabControl – seçilmiş bölmənin adını aşağı status sətrinə yazır.
        private void tabEsas_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!hazirdir) return;
            Status(tabEsas.SelectedTab.Text + " bölməsi açıldı.");
        }

        // Ad və soyad yazısı – ad TextBox-una fokuslanır.
        private void lblAd_Click(object sender, EventArgs e) { txtAd.Focus(); }

        // Ad TextBox-u – daxil olunan adı statusda göstərir.
        private void txtAd_TextChanged(object sender, EventArgs e)
        {
            if (hazirdir && !yenilenir) Status("Abituriyentin adı: " + txtAd.Text);
        }

        // Bal yazısı – imtahan balı xanasını seçir.
        private void lblBal_Click(object sender, EventArgs e) { nudBal.Focus(); }

        // NumericUpDown – imtahan balını dəyişəndə statusu yeniləyir.
        private void nudBal_ValueChanged(object sender, EventArgs e)
        {
            if (hazirdir && !yenilenir) Status("İmtahan balı: " + nudBal.Value);
        }

        // İxtisas yazısı – ComboBox siyahısını açır.
        private void lblIxtisas_Click(object sender, EventArgs e) { cmbIxtisas.DroppedDown = true; }

        // ComboBox – seçilmiş ixtisasın şərti keçid balını göstərir.
        private void cmbIxtisas_SelectedIndexChanged(object sender, EventArgs e)
        {
            Ixtisas ixtisas = IxtisasaGoreTap(cmbIxtisas.Text);
            if (ixtisas != null)
                lblIxtisasMelumat.Text = "Min. bal: " + ixtisas.MinBal + "  |  Plan yeri: " + ixtisas.PlanYeri;
        }

        // Telefon yazısı – əlaqə nömrəsi xanasına keçir.
        private void lblTelefon_Click(object sender, EventArgs e) { txtTelefon.Focus(); }

        // Telefon TextBox-u – əlaqə məlumatı daxil edildikdə statusu yeniləyir.
        private void txtTelefon_TextChanged(object sender, EventArgs e)
        {
            if (hazirdir && !yenilenir) Status("Əlaqə məlumatı dəyişdirildi.");
        }

        // Əlavə et düyməsi – yeni abituriyenti qeydiyyata alır.
        private void btnElave_Click(object sender, EventArgs e)
        {
            if (!MelumatDuzgundur()) return;
            Abituriyent a = new Abituriyent(novbetiId++, txtAd.Text.Trim(),
                (int)nudBal.Value, cmbIxtisas.Text, txtTelefon.Text.Trim());
            abituriyentler.Add(a);
            NeticeleriLegvEt();

            // Yeni qeyd mövcud filtrə görə gizli qalmasın.
            txtAxtar.Clear();
            cmbAxtarisIxtisas.SelectedIndex = 0;
            AbituriyentleriGoster(a.Id);
            Status(a.Ad + " qeydiyyata alındı.");
        }

        // Yenilə düyməsi – seçilmiş abituriyentin məlumatlarını dəyişir.
        private void btnYenile_Click(object sender, EventArgs e)
        {
            Abituriyent a = SecilmisAbituriyent();
            if (a == null) { Xeberdarliq("Cədvəldən abituriyent seçin."); return; }
            if (!MelumatDuzgundur()) return;

            a.Ad = txtAd.Text.Trim();
            a.Bal = (int)nudBal.Value;
            a.IxtisasAdi = cmbIxtisas.Text;
            a.Telefon = txtTelefon.Text.Trim();
            NeticeleriLegvEt();
            AbituriyentleriGoster(a.Id);
            Status("Məlumatlar yeniləndi.");
        }

        // Sil düyməsi – təsdiqdən sonra seçilmiş abituriyenti silir.
        private void btnSil_Click(object sender, EventArgs e)
        {
            Abituriyent a = SecilmisAbituriyent();
            if (a == null) { Xeberdarliq("Əvvəlcə abituriyent seçin."); return; }
            if (MessageBox.Show(a.Ad + " siyahıdan silinsin?", "Təsdiq",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            abituriyentler.Remove(a);
            NeticeleriLegvEt();
            AbituriyentleriGoster(0);
            QeydiyyatFormunuTemizle();
            Status("Abituriyent silindi.");
        }

        // Formanı təmizlə düyməsi – yeni qeyd üçün xanaları boşaldır.
        private void btnTemizle_Click(object sender, EventArgs e)
        {
            QeydiyyatFormunuTemizle();
            txtAd.Focus();
            Status("Qeydiyyat forması təmizləndi.");
        }

        // Axtarış TextBox-u – ad və qeydiyyat nömrəsi üzrə axtarır.
        private void txtAxtar_TextChanged(object sender, EventArgs e)
        {
            if (hazirdir) AbituriyentleriGoster(0);
        }

        // İxtisas filtri ComboBox-u – yalnız seçilmiş ixtisası göstərir.
        private void cmbAxtarisIxtisas_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (hazirdir) AbituriyentleriGoster(0);
        }

        // Filtri təmizlə düyməsi – bütün abituriyentləri göstərir.
        private void btnFiltrTemizle_Click(object sender, EventArgs e)
        {
            txtAxtar.Clear();
            cmbAxtarisIxtisas.SelectedIndex = 0;
            AbituriyentleriGoster(0);
            Status("Axtarış və filtr təmizləndi.");
        }

        // DataGridView – seçilmiş abituriyentin məlumatlarını xanalara gətirir.
        private void dgvAbituriyentler_SelectionChanged(object sender, EventArgs e)
        {
            if (!hazirdir || yenilenir) return;
            SecileniFormayaYaz();
        }

        // DataGridView – cədvəldəki abituriyentə klik edildikdə məlumatını göstərir.
        private void dgvAbituriyentler_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) SecileniFormayaYaz();
        }

        // Yeni qeyd üçün ad, bal, ixtisas və əlaqə sahələrini yoxlayır.
        private bool MelumatDuzgundur()
        {
            if (txtAd.Text.Trim().Length == 0)
            {
                Xeberdarliq("Ad və soyadı daxil edin.");
                txtAd.Focus();
                return false;
            }
            if (cmbIxtisas.SelectedIndex < 0)
            {
                Xeberdarliq("İxtisas seçin.");
                return false;
            }
            return true;
        }

        // Siyahıda seçilən abituriyenti qaytarır.
        private Abituriyent SecilmisAbituriyent()
        {
            if (dgvAbituriyentler.SelectedRows.Count == 0) return null;
            return dgvAbituriyentler.SelectedRows[0].Tag as Abituriyent;
        }

        // Cədvəldə seçilən məlumatları qeydiyyat formuna yazır.
        private void SecileniFormayaYaz()
        {
            Abituriyent a = SecilmisAbituriyent();
            if (a == null) return;
            yenilenir = true;
            txtAd.Text = a.Ad;
            nudBal.Value = a.Bal;
            cmbIxtisas.SelectedItem = a.IxtisasAdi;
            txtTelefon.Text = a.Telefon;
            yenilenir = false;
            lblSecilmis.Text = "Seçilmiş qeyd: #" + a.Id.ToString("0000");
            Status(a.Ad + " seçildi.");
        }

        // Qeydiyyat formasını boşaldır və cədvəldə seçimi ləğv edir.
        private void QeydiyyatFormunuTemizle()
        {
            yenilenir = true;
            dgvAbituriyentler.ClearSelection();
            txtAd.Clear();
            nudBal.Value = 0;
            cmbIxtisas.SelectedIndex = 0;
            txtTelefon.Clear();
            lblSecilmis.Text = "Yeni qeyd";
            yenilenir = false;
        }

        // Adına görə ixtisası tapır.
        private Ixtisas IxtisasaGoreTap(string ad)
        {
            foreach (Ixtisas i in ixtisaslar)
                if (i.Ad == ad) return i;
            return null;
        }

        // Abituriyent cədvəlini axtarışa və ixtisas filtrinə uyğun yeniləyir.
        private void AbituriyentleriGoster(int secilmisId)
        {
            yenilenir = true;
            dgvAbituriyentler.Rows.Clear();
            int secilmisSetir = -1;
            string axtar = txtAxtar.Text.Trim();

            foreach (Abituriyent a in abituriyentler)
            {
                bool adUyur = a.Ad.IndexOf(axtar, StringComparison.CurrentCultureIgnoreCase) >= 0
                    || a.Id.ToString("0000").Contains(axtar);
                bool ixtisasUyur = cmbAxtarisIxtisas.SelectedIndex <= 0
                    || a.IxtisasAdi == cmbAxtarisIxtisas.Text;
                if (!adUyur || !ixtisasUyur) continue;

                int index = dgvAbituriyentler.Rows.Add(a.Id.ToString("0000"), a.Ad, a.Bal,
                    a.IxtisasAdi, a.Telefon, a.Netice);
                dgvAbituriyentler.Rows[index].Tag = a;
                if (a.Id == secilmisId) secilmisSetir = index;
            }

            dgvAbituriyentler.ClearSelection();
            if (secilmisSetir >= 0)
            {
                dgvAbituriyentler.CurrentCell = dgvAbituriyentler.Rows[secilmisSetir].Cells[0];
                dgvAbituriyentler.Rows[secilmisSetir].Selected = true;
            }
            yenilenir = false;
            lblAbituriyentSay.Text = "Cəmi qeydiyyat: " + abituriyentler.Count;
            lblGorunenSay.Text = "Göstərilir: " + dgvAbituriyentler.Rows.Count;
            if (secilmisSetir >= 0) SecileniFormayaYaz();
            else lblSecilmis.Text = "Yeni qeyd / seçim yoxdur";
        }

        // Qəbul hesabla düyməsi – hər ixtisas üzrə bal sıralaması aparır.
        private void btnHesabla_Click(object sender, EventArgs e)
        {
            if (abituriyentler.Count == 0)
            {
                Xeberdarliq("Hesablamaq üçün əvvəlcə abituriyent əlavə edin.");
                return;
            }

            foreach (Ixtisas ixtisas in ixtisaslar)
            {
                List<Abituriyent> namizedler = new List<Abituriyent>();
                foreach (Abituriyent a in abituriyentler)
                    if (a.IxtisasAdi == ixtisas.Ad) namizedler.Add(a);

                // Əvvəl yüksək bal, bərabər balda əvvəlki qeydiyyat nömrəsi.
                namizedler.Sort(MuqayiseEt);
                int qebulSayi = 0;
                foreach (Abituriyent a in namizedler)
                {
                    if (a.Bal < ixtisas.MinBal)
                    {
                        a.Netice = "Qəbul olmadı";
                        a.Sebeb = "Bal minimum keçid balından aşağıdır.";
                    }
                    else if (qebulSayi < ixtisas.PlanYeri)
                    {
                        a.Netice = "Qəbul oldu";
                        a.Sebeb = "Minimum bal və plan yeri şərtlərini ödəyir.";
                        qebulSayi++;
                    }
                    else
                    {
                        a.Netice = "Qəbul olmadı";
                        a.Sebeb = "Bal kifayətdir, lakin plan yerləri dolub.";
                    }
                }
            }

            neticelerHazirdir = true;
            cmbNetice.SelectedIndex = 0;
            AbituriyentleriGoster(0);
            NeticeleriGoster();
            TabNeticeyeKec();
            Status("Qəbul nəticələri hesablandı.");
        }

        // Qəbul meyarları cədvəli – seçilən ixtisasın şərtlərini göstərir.
        private void dgvMeyarlar_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            Status(Convert.ToString(dgvMeyarlar.Rows[e.RowIndex].Cells[0].Value) + " üzrə qəbul meyarı.");
        }

        // Nəticələr filtri ComboBox-u – qəbul olanları və olmayanları ayırır.
        private void cmbNetice_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (hazirdir) NeticeleriGoster();
        }

        // Nəticələr cədvəli – seçilmiş abituriyentin qərarını sağ paneldə göstərir.
        private void dgvNeticeler_SelectionChanged(object sender, EventArgs e)
        {
            if (hazirdir && !yenilenir) NeticeMelumatiniGoster();
        }

        // Cədvəlin xanalarına klik edəndə seçilmiş nəticəni göstərir.
        private void dgvNeticeler_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0) NeticeMelumatiniGoster();
        }

        // Bildiriş paneli düyməsi – sağ paneli açır və bağlayır.
        private void btnBildiris_Click(object sender, EventArgs e)
        {
            bildirisAcik = !bildirisAcik;
            pnlBildiris.Visible = bildirisAcik;
            layNetice.ColumnStyles[2].Width = bildirisAcik ? 280 : 0;
            btnBildiris.Text = bildirisAcik ? "Bildirişləri bağla" : "Bildirişləri aç";
        }

        // Bildiriş siyahısı – klik edilən qərarın məlumatını statusa yazır.
        private void lstBildiris_SelectedIndexChanged(object sender, EventArgs e)
        {
            Abituriyent a = lstBildiris.SelectedItem as Abituriyent;
            if (a != null)
            {
                BildirisDetayiniGoster(a);
                Status(a.Ad + " — " + a.Netice);
            }
        }

        // Bildirişləri təmizlə düyməsi – yalnız bildiriş siyahısını boşaldır.
        private void btnBildirisTemizle_Click(object sender, EventArgs e)
        {
            lstBildiris.Items.Clear();
            Status("Bildirişlər təmizləndi. Qəbul nəticələri saxlanıldı.");
        }

        // Nəticələri sıfırla düyməsi – hesablanmış qərarları ləğv edir.
        private void btnSifirla_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Bütün qəbul nəticələri sıfırlansın?", "Təsdiq",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            NeticeleriLegvEt();
            AbituriyentleriGoster(0);
            Status("Qəbul nəticələri sıfırlandı.");
        }

        // Hesabatı saxla düyməsi – qəbul nəticəsini CSV faylına çıxarır.
        private void btnHesabat_Click(object sender, EventArgs e)
        {
            if (!neticelerHazirdir) { Xeberdarliq("Əvvəlcə qəbul nəticələrini hesablayın."); return; }
            dlgHesabat.ShowDialog(this);
        }

        // SaveFileDialog – seçilmiş fayla Azərbaycan dilində hesabat yazır.
        private void dlgHesabat_FileOk(object sender, CancelEventArgs e)
        {
            try
            {
                List<string> setirler = new List<string>();
                setirler.Add("Qeydiyyat;Ad və soyad;Bal;İxtisas;Nəticə;Səbəb");
                foreach (Abituriyent a in abituriyentler)
                    setirler.Add(a.Id.ToString("0000") + ";" + CsvXana(a.Ad) + ";" + a.Bal
                        + ";" + CsvXana(a.IxtisasAdi) + ";" + CsvXana(a.Netice) + ";" + CsvXana(a.Sebeb));
                File.WriteAllLines(dlgHesabat.FileName, setirler, new UTF8Encoding(true));
                Status("Hesabat saxlanıldı.");
            }
            catch (Exception xeta)
            {
                e.Cancel = true;
                Xeberdarliq("Hesabat saxlanılmadı: " + xeta.Message);
            }
        }

        // CSV mətnində dırnaqları düzgün saxlayır; cədvəl formulu kimi açılmasının qarşısını alır.
        private string CsvXana(string metn)
        {
            if (metn.Length > 0 && "=+-@\t\r\n".IndexOf(metn[0]) >= 0) metn = "'" + metn;
            return "\"" + metn.Replace("\"", "\"\"") + "\"";
        }

        // Balı böyükdən kiçiyə, bərabər balda nömrəni kiçikdən böyüyə sıralayır.
        private int MuqayiseEt(Abituriyent a, Abituriyent b)
        {
            int bal = b.Bal.CompareTo(a.Bal);
            if (bal != 0) return bal;
            return a.Id.CompareTo(b.Id);
        }

        // Qeydiyyat dəyişəndə köhnə qəbul nəticələri etibarsız olur.
        private void NeticeleriLegvEt()
        {
            neticelerHazirdir = false;
            foreach (Abituriyent a in abituriyentler)
            {
                a.Netice = "Gözləyir";
                a.Sebeb = "Qəbul hələ hesablanmayıb.";
            }
            lstBildiris.Items.Clear();
            NeticeleriGoster();
        }

        // Nəticə cədvəlini, plan yerlərini və say göstəricilərini yeniləyir.
        private void NeticeleriGoster()
        {
            if (!hazirdir) return;
            yenilenir = true;
            dgvNeticeler.Rows.Clear();
            dgvMeyarlar.Rows.Clear();
            int qebul = 0, imtina = 0, gozleyen = 0, umumiYer = 0;

            foreach (Ixtisas i in ixtisaslar)
            {
                int dolu = 0;
                foreach (Abituriyent a in abituriyentler)
                    if (a.IxtisasAdi == i.Ad && a.Netice == "Qəbul oldu") dolu++;
                dgvMeyarlar.Rows.Add(i.Ad, i.MinBal, i.PlanYeri, i.PlanYeri - dolu);
                umumiYer += i.PlanYeri;
            }

            foreach (Abituriyent a in abituriyentler)
            {
                if (a.Netice == "Qəbul oldu") qebul++;
                else if (a.Netice == "Qəbul olmadı") imtina++;
                else gozleyen++;
                if (cmbNetice.SelectedIndex > 0 && a.Netice != cmbNetice.Text) continue;

                int index = dgvNeticeler.Rows.Add(a.Id.ToString("0000"), a.Ad, a.Bal, a.IxtisasAdi, a.Netice);
                DataGridViewRow row = dgvNeticeler.Rows[index];
                row.Tag = a;
                if (a.Netice == "Qəbul oldu") row.Cells[4].Style.ForeColor = Color.FromArgb(20, 115, 77);
                else if (a.Netice == "Qəbul olmadı") row.Cells[4].Style.ForeColor = Color.FromArgb(174, 50, 62);
            }

            dgvNeticeler.ClearSelection();
            yenilenir = false;
            lblQebulSay.Text = "Qəbul: " + qebul;
            lblImtinaSay.Text = "Qəbul olmadı: " + imtina;
            lblGozleyenSay.Text = "Gözləyir: " + gozleyen;
            lblBosYer.Text = "Boş plan yeri: " + (umumiYer - qebul);
            lblNeticeStatus.Text = neticelerHazirdir ? "Nəticələr hesablanıb" : "Nəticələr hesablanmayıb";
            lblBildirisDetay.Text = "Ətraflı məlumat üçün nəticə cədvəlindən abituriyent seçin.";
        }

        // Qəbul hesablandıqdan sonra nəticələr bölməsinə keçir və bildirişlər yaradır.
        private void TabNeticeyeKec()
        {
            lstBildiris.Items.Clear();
            foreach (Abituriyent a in abituriyentler)
                lstBildiris.Items.Add(a);
            tabEsas.SelectedTab = tabQebul;
            if (dgvNeticeler.Rows.Count > 0)
            {
                dgvNeticeler.CurrentCell = dgvNeticeler.Rows[0].Cells[0];
                dgvNeticeler.Rows[0].Selected = true;
            }
            if (lstBildiris.Items.Count > 0)
                lstBildiris.SelectedIndex = 0;
        }

        // Sağ paneldə seçilmiş abituriyentin balını, ixtisasını və qərar səbəbini göstərir.
        private void NeticeMelumatiniGoster()
        {
            if (dgvNeticeler.SelectedRows.Count == 0)
            {
                lblBildirisDetay.Text = "Ətraflı məlumat üçün nəticə cədvəlindən abituriyent seçin.";
                return;
            }
            Abituriyent a = dgvNeticeler.SelectedRows[0].Tag as Abituriyent;
            if (a == null) return;
            BildirisDetayiniGoster(a);
        }

        // Seçilmiş abituriyentin ətraflı qərarını bildiriş panelinə yazır.
        private void BildirisDetayiniGoster(Abituriyent a)
        {
            lblBildirisDetay.Text = "#" + a.Id.ToString("0000") + "  " + a.Ad
                + "\n" + a.IxtisasAdi + "\nBal: " + a.Bal + "\n\n" + a.Netice + "\n" + a.Sebeb;
        }

        // StatusStrip – aşağıda son əməliyyat haqqında məlumat göstərir.
        private void Status(string metn) { tslStatus.Text = metn; }

        // Xəbərdarlıq mesajlarını bir yerdən göstərir.
        private void Xeberdarliq(string metn)
        {
            MessageBox.Show(metn, "Diqqət", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    // Abituriyentin bütün məlumatlarını bir obyekt daxilində saxlayan sinif.
    public class Abituriyent
    {
        public int Id;
        public string Ad;
        public int Bal;
        public string IxtisasAdi;
        public string Telefon;
        public string Netice;
        public string Sebeb;

        // Yeni abituriyent yaradır.
        public Abituriyent(int id, string ad, int bal, string ixtisas, string telefon)
        {
            Id = id;
            Ad = ad;
            Bal = bal;
            IxtisasAdi = ixtisas;
            Telefon = telefon;
            Netice = "Gözləyir";
            Sebeb = "Qəbul hələ hesablanmayıb.";
        }

        // ListBox-da abituriyentin qeydiyyat nömrəsini, adını və qərarını göstərir.
        public override string ToString()
        {
            return "#" + Id.ToString("0000") + " • " + Ad + " — " + Netice;
        }
    }

    // İxtisasın şərti keçid balını və plan yerini saxlayan sinif.
    public class Ixtisas
    {
        public string Ad;
        public int MinBal;
        public int PlanYeri;

        // Yeni ixtisas və qəbul şərtləri yaradır.
        public Ixtisas(string ad, int minBal, int planYeri)
        {
            Ad = ad;
            MinBal = minBal;
            PlanYeri = planYeri;
        }
    }
}
