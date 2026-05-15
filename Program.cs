#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Drawing;

namespace VideoCardCatalogWinForms
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new MainForm());
        }
    }

    // Базовий клас. Містить спільні характеристики відеокарт.
    abstract class VideoCard
    {
        public int Code { get; set; }
        public string Manufacturer { get; set; }
        public string Model { get; set; }
        public string CardClass { get; set; }
        public int MemoryMb { get; set; }
        public string MemoryType { get; set; }
        public int MemoryFrequencyMHz { get; set; }
        public string Resolution { get; set; }
        public decimal Price { get; set; }
        public abstract string Type { get; }

        protected VideoCard()
        {
            Code = 0;
            Manufacturer = "Невідомо";
            Model = "Невідомо";
            CardClass = "Невідомо";
            MemoryMb = 0;
            MemoryType = "Невідомо";
            MemoryFrequencyMHz = 0;
            Resolution = "Невідомо";
            Price = 0;
        }

        protected VideoCard(int code, string manufacturer, string model, string cardClass,
            int memoryMb, string memoryType, int memoryFrequencyMHz, string resolution, decimal price)
        {
            Code = code;
            Manufacturer = manufacturer;
            Model = model;
            CardClass = cardClass;
            MemoryMb = memoryMb;
            MemoryType = memoryType;
            MemoryFrequencyMHz = memoryFrequencyMHz;
            Resolution = resolution;
            Price = price;
        }

        public virtual decimal CalculatePurchasePrice(int quantity)
        {
            return Price * quantity;
        }

        public string ToFileLine()
        {
            return string.Join(";",
                Type,
                Code,
                Manufacturer,
                Model,
                CardClass,
                MemoryMb,
                MemoryType,
                MemoryFrequencyMHz,
                Resolution,
                Price.ToString(CultureInfo.InvariantCulture));
        }
    }

    // Похідний клас для геймерських відеокарт.
    class GamingVideoCard : VideoCard
    {
        public override string Type => "Gaming";

        public GamingVideoCard()
        {
            CardClass = "Геймерська";
        }

        public GamingVideoCard(int code, string manufacturer, string model, int memoryMb,
            string memoryType, int memoryFrequencyMHz, string resolution, decimal price)
            : base(code, manufacturer, model, "Геймерська", memoryMb, memoryType, memoryFrequencyMHz, resolution, price)
        {
        }

        public override decimal CalculatePurchasePrice(int quantity)
        {
            decimal total = Price * quantity;
            decimal discount = 0;

            if (Price > 30000)
            {
                discount += 0.05m;
            }

            if (quantity >= 3)
            {
                discount += 0.10m;
            }

            return total * (1 - discount);
        }
    }

    // Похідний клас для мультимедійних та інших відеокарт.
    class MultimediaVideoCard : VideoCard
    {
        public override string Type => "Multimedia";

        public MultimediaVideoCard()
        {
            CardClass = "Мультимедійна";
        }

        public MultimediaVideoCard(int code, string manufacturer, string model, string cardClass,
            int memoryMb, string memoryType, int memoryFrequencyMHz, string resolution, decimal price)
            : base(code, manufacturer, model, cardClass, memoryMb, memoryType, memoryFrequencyMHz, resolution, price)
        {
        }

        public override decimal CalculatePurchasePrice(int quantity)
        {
            decimal total = Price * quantity;
            decimal discount = 0;

            if (Price > 10000)
            {
                discount = 0.03m;
            }

            return total * (1 - discount);
        }
    }

    class MainForm : Form
    {
        private readonly string _fileName = Path.Combine(Application.StartupPath, "videocards.txt");
        private LinkedList<VideoCard> _videoCards = new LinkedList<VideoCard>();
        private LinkedListNode<VideoCard>? _currentNode;

        // Список вузлів, які зараз відображаються у таблиці.
        // Він потрібен, щоб кнопки "Попередня" і "Наступна" працювали не тільки
        // для всіх записів, а й після фільтрації, пошуку або сортування.
        private readonly List<LinkedListNode<VideoCard>> _currentViewNodes = new List<LinkedListNode<VideoCard>>();
        private int _currentViewIndex = -1;

        private readonly DataGridView _grid = new DataGridView();
        private readonly ComboBox _typeBox = new ComboBox();
        private readonly TextBox _codeBox = new TextBox();
        private readonly TextBox _manufacturerBox = new TextBox();
        private readonly TextBox _modelBox = new TextBox();
        private readonly TextBox _classBox = new TextBox();
        private readonly TextBox _memoryMbBox = new TextBox();
        private readonly TextBox _memoryTypeBox = new TextBox();
        private readonly TextBox _frequencyBox = new TextBox();
        private readonly TextBox _resolutionBox = new TextBox();
        private readonly TextBox _priceBox = new TextBox();
        private readonly TextBox _quantityBox = new TextBox();
        private readonly Label _statusLabel = new Label();

        public MainForm()
        {
            Text = "Каталог відеокарт — курсова робота ООП, варіант 12";
            Width = 1180;
            Height = 760;
            StartPosition = FormStartPosition.CenterScreen;

            BuildInterface();
            EnsureFileExists();
            LoadFromFile();
            RefreshGrid(_videoCards);
            MoveToFirst();
        }

        private void BuildInterface()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(10)
            };

            root.RowStyles.Add(new RowStyle(SizeType.Percent, 52));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 38));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            Controls.Add(root);

            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.MultiSelect = false;
            _grid.SelectionChanged += GridSelectionChanged;
            root.Controls.Add(_grid, 0, 0);

            var middle = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1
            };
            middle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            middle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            root.Controls.Add(middle, 0, 1);

            var inputPanel = CreateInputPanel();
            middle.Controls.Add(inputPanel, 0, 0);

            var buttonPanel = CreateButtonPanel();
            middle.Controls.Add(buttonPanel, 1, 0);

            _statusLabel.Dock = DockStyle.Fill;
            _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            _statusLabel.Font = new Font(Font.FontFamily, 10, FontStyle.Regular);
            root.Controls.Add(_statusLabel, 0, 2);
        }

        private Control CreateInputPanel()
        {
            var group = new GroupBox
            {
                Text = "Дані відеокарти",
                Dock = DockStyle.Fill
            };

            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 6,
                Padding = new Padding(8)
            };

            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            for (int i = 0; i < 6; i++)
            {
                panel.RowStyles.Add(new RowStyle(SizeType.Percent, 16.6f));
            }

            _typeBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _typeBox.Items.AddRange(new object[] { "Gaming", "Multimedia" });
            _typeBox.SelectedIndex = 0;
            _typeBox.SelectedIndexChanged += (_, _) =>
            {
                if (_typeBox.SelectedItem?.ToString() == "Gaming")
                {
                    _classBox.Text = "Геймерська";
                    _classBox.ReadOnly = true;
                }
                else
                {
                    _classBox.ReadOnly = false;
                    if (_classBox.Text == "Геймерська")
                    {
                        _classBox.Text = "Мультимедійна";
                    }
                }
            };

            AddLabeledControl(panel, "Тип:", _typeBox, 0, 0);
            AddLabeledControl(panel, "Код:", _codeBox, 0, 1);
            AddLabeledControl(panel, "Виробник:", _manufacturerBox, 1, 0);
            AddLabeledControl(panel, "Модель:", _modelBox, 1, 1);
            AddLabeledControl(panel, "Клас:", _classBox, 2, 0);
            AddLabeledControl(panel, "Пам'ять, МБ:", _memoryMbBox, 2, 1);
            AddLabeledControl(panel, "Тип пам'яті:", _memoryTypeBox, 3, 0);
            AddLabeledControl(panel, "Частота, МГц:", _frequencyBox, 3, 1);
            AddLabeledControl(panel, "Роздільна здатність:", _resolutionBox, 4, 0);
            AddLabeledControl(panel, "Ціна, грн:", _priceBox, 4, 1);
            AddLabeledControl(panel, "Кількість для розрахунку:", _quantityBox, 5, 0);

            _quantityBox.Text = "1";
            group.Controls.Add(panel);
            return group;
        }

        private static void AddLabeledControl(TableLayoutPanel panel, string labelText, Control control, int row, int pair)
        {
            int labelColumn = pair == 0 ? 0 : 2;
            int controlColumn = pair == 0 ? 1 : 3;

            var label = new Label
            {
                Text = labelText,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            control.Dock = DockStyle.Fill;
            panel.Controls.Add(label, labelColumn, row);
            panel.Controls.Add(control, controlColumn, row);
        }

        private Control CreateButtonPanel()
        {
            var group = new GroupBox
            {
                Text = "Операції",
                Dock = DockStyle.Fill
            };

            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 7,
                Padding = new Padding(8)
            };

            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            for (int i = 0; i < 7; i++)
            {
                panel.RowStyles.Add(new RowStyle(SizeType.Percent, 14.2f));
            }

            AddButton(panel, "Показати всі", 0, 0, (_, _) => RefreshGrid(_videoCards));
            AddButton(panel, "Зберегти у файл", 0, 1, (_, _) => SaveToFile());
            AddButton(panel, "Додати", 1, 0, (_, _) => AddCard());
            AddButton(panel, "Редагувати", 1, 1, (_, _) => EditCurrentCard());
            AddButton(panel, "Видалити", 2, 0, (_, _) => DeleteCurrentCard());
            AddButton(panel, "Сортувати за ціною", 2, 1, (_, _) => SortByPrice());
            AddButton(panel, "Тільки геймерські", 3, 0, (_, _) => ShowGamingCards());
            AddButton(panel, "Пошук за виробником", 3, 1, (_, _) => SearchByManufacturer());
            AddButton(panel, "Найдешевша геймерська", 4, 0, (_, _) => ShowCheapestGaming());
            AddButton(panel, "Розрахувати знижку", 4, 1, (_, _) => CalculateDiscount());
            AddButton(panel, "← Попередня", 5, 0, (_, _) => MovePrevious());
            AddButton(panel, "Наступна →", 5, 1, (_, _) => MoveNext());
            AddButton(panel, "Очистити поля", 6, 0, (_, _) => ClearFields());
            AddButton(panel, "Перечитати файл", 6, 1, (_, _) => { LoadFromFile(); RefreshGrid(_videoCards); MoveToFirst(); });

            group.Controls.Add(panel);
            return group;
        }

        private static void AddButton(TableLayoutPanel panel, string text, int row, int col, EventHandler action)
        {
            var button = new Button
            {
                Text = text,
                Dock = DockStyle.Fill,
                Height = 36
            };
            button.Click += action;
            panel.Controls.Add(button, col, row);
        }

        private void EnsureFileExists()
        {
            if (File.Exists(_fileName))
            {
                return;
            }

            string[] defaultData =
            {
                "Gaming;1;GigaByte;RTX 4070 Gaming OC;Геймерська;12288;GDDR6X;21000;7680x4320;36500",
                "Multimedia;2;ASUS;GT 1030 Silent;Мультимедійна;2048;GDDR5;6008;4096x2160;4800",
                "Gaming;3;MSI;RTX 3060 Ventus;Геймерська;12288;GDDR6;15000;7680x4320;31000",
                "Multimedia;4;Sapphire;RX 6400 Pulse;Мультимедійна;4096;GDDR6;16000;7680x4320;11500",
                "Gaming;5;PowerColor;RX 6700 XT Fighter;Геймерська;12288;GDDR6;16000;7680x4320;28500"
            };

            File.WriteAllLines(_fileName, defaultData, Encoding.UTF8);
        }

        private void LoadFromFile()
        {
            _videoCards.Clear();

            foreach (string line in File.ReadAllLines(_fileName, Encoding.UTF8))
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                string[] parts = line.Split(';');
                if (parts.Length != 10)
                {
                    continue;
                }

                string type = parts[0];
                int code = int.Parse(parts[1]);
                string manufacturer = parts[2];
                string model = parts[3];
                string cardClass = parts[4];
                int memoryMb = int.Parse(parts[5]);
                string memoryType = parts[6];
                int memoryFrequency = int.Parse(parts[7]);
                string resolution = parts[8];
                decimal price = decimal.Parse(parts[9], CultureInfo.InvariantCulture);

                if (type == "Gaming")
                {
                    _videoCards.AddLast(new GamingVideoCard(code, manufacturer, model, memoryMb, memoryType, memoryFrequency, resolution, price));
                }
                else
                {
                    _videoCards.AddLast(new MultimediaVideoCard(code, manufacturer, model, cardClass, memoryMb, memoryType, memoryFrequency, resolution, price));
                }
            }

            _currentNode = _videoCards.First;
            SetStatus($"Завантажено записів: {_videoCards.Count}");
        }

        private void SaveToFile()
        {
            File.WriteAllLines(_fileName, _videoCards.Select(card => card.ToFileLine()), Encoding.UTF8);
            SetStatus("Дані збережено у файл videocards.txt");
        }

        private void RefreshGrid(IEnumerable<VideoCard> cards)
        {
            List<VideoCard> visibleCards = cards.ToList();

            _currentViewNodes.Clear();
            foreach (VideoCard card in visibleCards)
            {
                LinkedListNode<VideoCard>? node = FindNodeByCode(card.Code);
                if (node != null)
                {
                    _currentViewNodes.Add(node);
                }
            }

            _grid.DataSource = visibleCards.Select(card => new
            {
                card.Code,
                Тип = card.Type,
                Виробник = card.Manufacturer,
                Модель = card.Model,
                Клас = card.CardClass,
                Память_МБ = card.MemoryMb,
                Тип_памяті = card.MemoryType,
                Частота_МГц = card.MemoryFrequencyMHz,
                Роздільна_здатність = card.Resolution,
                Ціна = card.Price
            }).ToList();

            if (_currentViewNodes.Count == 0)
            {
                _currentNode = null;
                _currentViewIndex = -1;
                ClearFields();
                SetStatus("Записів для відображення не знайдено.");
                return;
            }

            if (_currentNode == null || !_currentViewNodes.Contains(_currentNode))
            {
                _currentViewIndex = 0;
                _currentNode = _currentViewNodes[0];
            }
            else
            {
                _currentViewIndex = _currentViewNodes.IndexOf(_currentNode);
            }

            ShowCardInFields(_currentNode.Value);
            SelectGridRowByCode(_currentNode.Value.Code);
            SetStatus($"Відображено записів: {_grid.Rows.Count}");
        }

        private void GridSelectionChanged(object? sender, EventArgs e)
        {
            if (_grid.CurrentRow == null || _grid.CurrentRow.Cells["Code"].Value == null)
            {
                return;
            }

            int code = Convert.ToInt32(_grid.CurrentRow.Cells["Code"].Value);
            LinkedListNode<VideoCard>? node = FindNodeByCode(code);
            if (node != null)
            {
                _currentNode = node;
                _currentViewIndex = _currentViewNodes.IndexOf(node);
                ShowCardInFields(node.Value);
            }
        }

        private LinkedListNode<VideoCard>? FindNodeByCode(int code)
        {
            LinkedListNode<VideoCard>? node = _videoCards.First;
            while (node != null)
            {
                if (node.Value.Code == code)
                {
                    return node;
                }
                node = node.Next;
            }
            return null;
        }

        private void ShowCardInFields(VideoCard card)
        {
            _typeBox.SelectedItem = card.Type;
            _codeBox.Text = card.Code.ToString();
            _manufacturerBox.Text = card.Manufacturer;
            _modelBox.Text = card.Model;
            _classBox.Text = card.CardClass;
            _memoryMbBox.Text = card.MemoryMb.ToString();
            _memoryTypeBox.Text = card.MemoryType;
            _frequencyBox.Text = card.MemoryFrequencyMHz.ToString();
            _resolutionBox.Text = card.Resolution;
            _priceBox.Text = card.Price.ToString(CultureInfo.InvariantCulture);
        }

        private VideoCard CreateCardFromFields()
        {
            int code = ParseInt(_codeBox.Text, "Код");
            string manufacturer = ReadText(_manufacturerBox.Text, "Виробник");
            string model = ReadText(_modelBox.Text, "Модель");
            string cardClass = ReadText(_classBox.Text, "Клас");
            int memoryMb = ParseInt(_memoryMbBox.Text, "Обсяг пам'яті");
            string memoryType = ReadText(_memoryTypeBox.Text, "Тип пам'яті");
            int frequency = ParseInt(_frequencyBox.Text, "Частота пам'яті");
            string resolution = ReadText(_resolutionBox.Text, "Роздільна здатність");
            decimal price = ParseDecimal(_priceBox.Text, "Ціна");

            string selectedType = _typeBox.SelectedItem?.ToString() ?? "Gaming";
            if (selectedType == "Gaming")
            {
                return new GamingVideoCard(code, manufacturer, model, memoryMb, memoryType, frequency, resolution, price);
            }

            return new MultimediaVideoCard(code, manufacturer, model, cardClass, memoryMb, memoryType, frequency, resolution, price);
        }

        private void AddCard()
        {
            try
            {
                VideoCard card = CreateCardFromFields();
                if (FindNodeByCode(card.Code) != null)
                {
                    MessageBox.Show("Відеокарта з таким кодом уже існує.", "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                _videoCards.AddLast(card);
                _currentNode = _videoCards.Last;
                SaveToFile();
                RefreshGrid(_videoCards);
                ShowCardInFields(card);
                SetStatus("Відеокарту додано.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Помилка введення", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void EditCurrentCard()
        {
            try
            {
                if (_currentNode == null)
                {
                    MessageBox.Show("Спочатку оберіть запис для редагування.");
                    return;
                }

                VideoCard edited = CreateCardFromFields();
                LinkedListNode<VideoCard>? existing = FindNodeByCode(edited.Code);
                if (existing != null && existing != _currentNode)
                {
                    MessageBox.Show("Інший запис із таким кодом уже існує.", "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                _currentNode.Value = edited;
                SaveToFile();
                RefreshGrid(_videoCards);
                ShowCardInFields(edited);
                SetStatus("Запис відредаговано.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Помилка введення", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DeleteCurrentCard()
        {
            if (_currentNode == null)
            {
                MessageBox.Show("Спочатку оберіть запис для видалення.");
                return;
            }

            DialogResult result = MessageBox.Show("Видалити обрану відеокарту?", "Підтвердження",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (result != DialogResult.Yes)
            {
                return;
            }

            LinkedListNode<VideoCard>? nextNode = _currentNode.Next ?? _currentNode.Previous;
            _videoCards.Remove(_currentNode);
            _currentNode = nextNode;

            SaveToFile();
            RefreshGrid(_videoCards);

            if (_currentNode != null)
            {
                ShowCardInFields(_currentNode.Value);
            }
            else
            {
                ClearFields();
            }

            SetStatus("Запис видалено.");
        }

        private void SortByPrice()
        {
            _videoCards = new LinkedList<VideoCard>(_videoCards.OrderBy(card => card.Price));
            _currentNode = _videoCards.First;
            SaveToFile();
            RefreshGrid(_videoCards);
            MoveToFirst();
            SetStatus("Колекцію впорядковано за ціною в порядку зростання.");
        }

        private void ShowGamingCards()
        {
            Predicate<VideoCard> isGaming = card => card is GamingVideoCard;
            RefreshGrid(_videoCards.Where(card => isGaming(card)));
            SetStatus("Відображено тільки геймерські відеокарти.");
        }

        private void SearchByManufacturer()
        {
            string manufacturer = _manufacturerBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(manufacturer))
            {
                MessageBox.Show("Введіть виробника у поле 'Виробник'.");
                return;
            }

            Predicate<VideoCard> hasManufacturer = card =>
                card.Manufacturer.Contains(manufacturer, StringComparison.OrdinalIgnoreCase);

            RefreshGrid(_videoCards.Where(card => hasManufacturer(card)));
            SetStatus($"Пошук за виробником: {manufacturer}");
        }

        private void ShowCheapestGaming()
        {
            VideoCard? card = _videoCards
                .Where(item => item is GamingVideoCard)
                .OrderBy(item => item.Price)
                .FirstOrDefault();

            if (card == null)
            {
                MessageBox.Show("Геймерські відеокарти не знайдено.");
                return;
            }

            RefreshGrid(new[] { card });
            _currentNode = FindNodeByCode(card.Code);
            ShowCardInFields(card);
            SetStatus("Знайдено найдешевшу геймерську відеокарту.");
        }

        private void CalculateDiscount()
        {
            if (_currentNode == null)
            {
                MessageBox.Show("Спочатку оберіть відеокарту.");
                return;
            }

            try
            {
                int quantity = ParseInt(_quantityBox.Text, "Кількість");
                if (quantity <= 0)
                {
                    MessageBox.Show("Кількість має бути більшою за 0.");
                    return;
                }

                VideoCard card = _currentNode.Value;
                decimal total = card.Price * quantity;
                decimal result = card.CalculatePurchasePrice(quantity);
                decimal discount = total - result;

                MessageBox.Show(
                    $"Модель: {card.Model}\n" +
                    $"Кількість: {quantity}\n" +
                    $"Вартість без знижки: {total:F2} грн\n" +
                    $"Сума знижки: {discount:F2} грн\n" +
                    $"Вартість до сплати: {result:F2} грн",
                    "Розрахунок вартості купівлі",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                SetStatus("Розраховано вартість купівлі зі знижкою.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Помилка введення", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void MoveToFirst()
        {
            if (_currentViewNodes.Count == 0)
            {
                _currentNode = null;
                _currentViewIndex = -1;
                SetStatus("Колекція порожня або записи не відображаються.");
                return;
            }

            _currentViewIndex = 0;
            _currentNode = _currentViewNodes[_currentViewIndex];
            ShowCardInFields(_currentNode.Value);
            SelectGridRowByCode(_currentNode.Value.Code);
            SetStatus("Показано перший елемент поточного списку LinkedList<T>.");
        }

        private void MovePrevious()
        {
            if (_currentViewNodes.Count == 0)
            {
                SetStatus("Немає записів для переходу.");
                return;
            }

            if (_currentViewIndex > 0)
            {
                _currentViewIndex--;
                _currentNode = _currentViewNodes[_currentViewIndex];
                ShowCardInFields(_currentNode.Value);
                SelectGridRowByCode(_currentNode.Value.Code);
                SetStatus("Перехід до попереднього елемента поточного списку.");
            }
            else
            {
                SetStatus("Це перший елемент поточного списку.");
            }
        }

        private void MoveNext()
        {
            if (_currentViewNodes.Count == 0)
            {
                SetStatus("Немає записів для переходу.");
                return;
            }

            if (_currentViewIndex < _currentViewNodes.Count - 1)
            {
                _currentViewIndex++;
                _currentNode = _currentViewNodes[_currentViewIndex];
                ShowCardInFields(_currentNode.Value);
                SelectGridRowByCode(_currentNode.Value.Code);
                SetStatus("Перехід до наступного елемента поточного списку.");
            }
            else
            {
                SetStatus("Це останній елемент поточного списку.");
            }
        }

        private void SelectGridRowByCode(int code)
        {
            foreach (DataGridViewRow row in _grid.Rows)
            {
                if (row.Cells["Code"].Value != null && Convert.ToInt32(row.Cells["Code"].Value) == code)
                {
                    row.Selected = true;
                    _grid.CurrentCell = row.Cells[0];
                    return;
                }
            }
        }

        private void ClearFields()
        {
            _typeBox.SelectedIndex = 0;
            _codeBox.Clear();
            _manufacturerBox.Clear();
            _modelBox.Clear();
            _classBox.Text = "Геймерська";
            _memoryMbBox.Clear();
            _memoryTypeBox.Clear();
            _frequencyBox.Clear();
            _resolutionBox.Clear();
            _priceBox.Clear();
            _quantityBox.Text = "1";
            SetStatus("Поля очищено.");
        }

        private static int ParseInt(string value, string fieldName)
        {
            if (int.TryParse(value, out int result) && result >= 0)
            {
                return result;
            }

            throw new ArgumentException($"Поле '{fieldName}' має містити невід'ємне ціле число.");
        }

        private static decimal ParseDecimal(string value, string fieldName)
        {
            string normalized = value.Replace(',', '.');
            if (decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal result) && result >= 0)
            {
                return result;
            }

            throw new ArgumentException($"Поле '{fieldName}' має містити невід'ємне число.");
        }

        private static string ReadText(string value, string fieldName)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }

            throw new ArgumentException($"Поле '{fieldName}' не може бути порожнім.");
        }

        private void SetStatus(string message)
        {
            _statusLabel.Text = message;
        }
    }
}
