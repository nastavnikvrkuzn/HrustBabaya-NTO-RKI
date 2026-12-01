using UnityEngine;
using UnityEngine.SceneManagement;

namespace HrustVectorDemo
{
    public sealed class WorkshopHUD : MonoBehaviour
    {
        public TableStation table;
        public TextAsset orders;
        public Texture2D ticketIcon, jarIcon, waterIcon, heatIcon, pepperIcon, coinIcon;
        public float heatSeconds = 4, warmSeconds = 3, coolSeconds = 8;
        DemoShift shift;
        float until = -1, sealStart = -1, washAmount, salt = 50, scale;
        bool washing, tracing;
        float angle, arc;
        int liquidIndex;
        readonly string[] liquids = {"рассол", "маринад", "соус"};
        GUIStyle heading, body, small, action;
        readonly Color ink = new Color(.12f, .15f, .10f);
        readonly Color paper = new Color(.95f, .92f, .81f);
        readonly Color green = new Color(.68f, .81f, .49f);
        float y;
        const float Width = 360;
        float originalFov;
        const string Mentor = "Бабай оставил ключ и тетрадь. В первой записке бабушка просит мягкие огурчики.";
        void Start()
        {
            if (OrderBook.TryRead(orders, out var book))
                shift = new DemoShift(book.orders);
            originalFov = table.view.fieldOfView;
            FitCamera();
        }

        void FitCamera()
        {
            scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            float left = (Width + 24) * scale / Screen.width;
            table.view.rect = new Rect(left, 0, 1 - left, 1);
            float ratio = table.view.pixelWidth / (float)Mathf.Max(1, table.view.pixelHeight);
            table.view.fieldOfView = 2 * Mathf.Atan(Mathf.Tan(originalFov * .5f * Mathf.Deg2Rad) * Mathf.Max(1, 1.76f / ratio)) * Mathf.Rad2Deg;
        }

        void Update()
        {
            if (!table || originalFov == 0)
                return;
            FitCamera();
            if (shift == null)
                return;
            if (shift.Stage == Phase.Wash && washing && Input.GetMouseButton(0))
            {
                washAmount += Time.deltaTime;
                if (washAmount >= 1.2f)
                {
                    washing = false;
                    table.Sound(table.waterSound);
                    shift.Washed();
                }
            }

            if (Input.GetMouseButtonUp(0))
                washing = false;
            if (shift.Stage == Phase.Seal && sealStart >= 0)
            {
                table.Turn(Mathf.Clamp01((Time.time - sealStart) / 2f));
                if (Time.time - sealStart > 2.35f)
                    StopSeal(false);
            }

            if (until < 0 || Time.time < until)
                return;
            until = -1;
            switch (shift.Stage)
            {
                case Phase.Sterilize:
                    shift.Sterilized();
                    break;
                case Phase.Warm:
                    shift.Warmed();
                    break;
                case Phase.Cool:
                    table.StandUp();
                    shift.Cooled();
                    break;
            }
        }

        void StopSeal(bool ok)
        {
            sealStart = -1;
            shift.Seal(ok);
            table.FinishSeal();
            until = Time.time + coolSeconds;
        }

        void NewJar()
        {
            table.ResetTable();
            washAmount = 0;
            washing = false;
            salt = 50;
            arc = 0;
            tracing = false;
            liquidIndex = 0;
            sealStart = until = -1;
        }

        void Styles()
        {
            var font = Font.CreateDynamicFontFromOSFont("Arial", 22);
            body = new GUIStyle(GUI.skin.label)
            {font = font, fontSize = 20, wordWrap = true};
            body.normal.textColor = ink;
            small = new GUIStyle(body)
            {fontSize = 16};
            heading = new GUIStyle(body)
            {fontSize = 30, fontStyle = FontStyle.Bold};
            action = new GUIStyle(GUI.skin.button)
            {font = font, fontSize = 19, wordWrap = true};
        }

        void Box(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void Label(string value, GUIStyle style)
        {
            float h = style.CalcHeight(new GUIContent(value), Width - 36) + 4;
            GUI.Label(new Rect(18, y, Width - 36, h), value, style);
            y += h + 5;
        }

        bool Button(string label)
        {
            var rect = new Rect(18, y, Width - 36, 46);
            y += 53;
            return GUI.Button(rect, label, action);
        }

        int Remaining() => Mathf.Max(0, Mathf.CeilToInt(until - Time.time));
        void Timed(string text, float seconds)
        {
            if (until >= 0)
                Label("Осталось " + Remaining() + " с", heading);
            else if (Button(text))
                until = Time.time + seconds;
        }

        void OnGUI()
        {
            if (originalFov == 0)
                return;
            if (body == null)
                Styles();
            if (shift != null && shift.Stage == Phase.Pack && table.DragPiece(Event.current, shift.Packed, scale))
                shift.Pack();
            var old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            Box(new Rect(0, 0, Width + 24, Screen.height / scale), ink);
            Box(new Rect(10, 10, Width, Screen.height / scale - 20), paper);
            GUI.BeginGroup(new Rect(10, 10, Width, Screen.height / scale - 20));
            y = 14;
            if (shift == null)
                Label("Не удалось прочитать заказы. Проверь файл Orders.json и поле Orders.", body);
            else
            {
                Texture2D icon = ticketIcon;
                switch (shift.Stage)
                {
                    case Phase.Recipe:
                        icon = pepperIcon;
                        break;
                    case Phase.Sterilize:
                    case Phase.Warm:
                        icon = heatIcon;
                        break;
                    case Phase.Wash:
                    case Phase.Pour:
                        icon = waterIcon;
                        break;
                    case Phase.Cut:
                    case Phase.Pack:
                    case Phase.Seal:
                    case Phase.Cool:
                        icon = jarIcon;
                        break;
                    case Phase.Receipt:
                    case Phase.Summary:
                        icon = coinIcon;
                        break;
                }

                if (icon)
                    GUI.DrawTexture(new Rect(Width - 60, 12, 40, 40), icon, ScaleMode.ScaleToFit, true);
                Label($"СМЕНА {shift.Day}    /    ЗАКАЗ {shift.Number} ИЗ {shift.Count}", small);
                Label(shift.Stage == Phase.Summary ? "Итоги смены" : shift.Ticket.customer, heading);
                Label($"Монеты {shift.Coins}    •    Репутация {shift.Reputation}    •    Перец {shift.Stock}", small);
                Box(new Rect(18, y, Width - 36, 2), green);
                y += 14;
                DrawPhase();
            }

            GUI.EndGroup();
            if (shift != null)
                DrawMarkers();
            GUI.matrix = old;
        }

        void DrawMarkers()
        {
            if (shift.Stage == Phase.Seal && sealStart < 0)
                DrawWheel();
            if (shift.Stage == Phase.Cut)
            {
                Vector2 p = table.CutPoint / scale;
                if (GUI.Button(new Rect(p.x - 62, p.y - 22, 124, 44), "Нарезать", action))
                {
                    table.Chop();
                    shift.Cut();
                }
            }

            if (shift.Stage == Phase.Pack)
            {
                Vector2 p = table.PiecePoint(shift.Packed) / scale;
                Vector2 j = table.JarPoint / scale;
                GUI.Box(new Rect(p.x - 50, p.y + 18, 100, 28), "Ломтик " + (shift.Packed + 1));
                GUI.Box(new Rect(j.x - 45, j.y - 38, 90, 28), "↓ Банка");
                Box(new Rect(j.x - 3, j.y - 3, 6, 6), green);
            }
        }

        void DrawWheel()
        {
            Vector2 center = table.JarPoint / scale;
            var e = Event.current;
            var offset = e.mousePosition - center;
            float degrees = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12;
                Vector2 p = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 50;
                Box(new Rect(p.x - 3, p.y - 3, 7, 7), i * 15 <= arc ? green : paper);
            }

            GUI.Box(new Rect(center.x - 27, center.y - 12, 54, 25), Mathf.FloorToInt(arc / 3.6f) + "%");
            if (e.type == EventType.MouseDown && e.button == 0 && offset.magnitude <= 78 && offset.magnitude >= 22)
            {
                tracing = true;
                angle = degrees;
                e.Use();
            }
            else if (tracing && e.type == EventType.MouseDrag)
            {
                if (offset.magnitude >= 18 && offset.magnitude <= 100)
                {
                    // переход через ноль градусов
                    arc = Mathf.Clamp(arc + Mathf.DeltaAngle(angle, degrees), 0, 360);
                    table.Turn(arc / 360);
                }

                angle = degrees;
                e.Use();
                if (arc >= 358)
                {
                    tracing = false;
                    if (shift.Number == 1)
                        StopSeal(true);
                    else
                        sealStart = Time.time;
                }
            }
            else if (e.type == EventType.MouseUp)
                tracing = false;
        }

        void DrawPhase()
        {
            var order = shift.Ticket;
            switch (shift.Stage)
            {
                case Phase.Note:
                    DrawNote();
                    break;
                case Phase.Recipe:
                    DrawRecipe();
                    break;
                case Phase.Sterilize:
                    Label("1. Подготовь банку", heading);
                    Label("Промой банку с содой и включи стерилизатор. После прогрева переходи к огурцу.", body);
                    Timed("Промыть и включить", shift.Rack ? 2 : heatSeconds);
                    break;
                case Phase.Wash:
                    DrawWash();
                    break;
                case Phase.Cut:
                    Label("Нарежь огурец", heading);
                    Label("Нажми «Нарезать» над огурцом на доске. Появятся три ломтика.", body);
                    break;
                case Phase.Pack:
                    Label("3. Уложи ломтики", heading);
                    Label("Зажми отмеченный ломтик и перенеси к зелёной точке на горлышке. Отпусти мышь. Если промахнулся, повтори.", body);
                    Label($"В банке {shift.Packed} из 3", heading);
                    break;
                case Phase.Pour:
                    DrawBrine();
                    break;
                case Phase.Warm:
                    Label("Прогрей заготовку", heading);
                    Label("Банка наполнена. Начни пастеризацию.", body);
                    Timed("Включить прогрев", warmSeconds);
                    break;
                case Phase.Seal:
                    DrawSeal();
                    break;
                case Phase.Cool:
                    Label("Банка остывает", heading);
                    Label("До выдачи " + Remaining() + " с", body);
                    if (shift.Number == 1 && !shift.CrateReturned && !order.deliveryLate && Button("Сдать пустой ящик • +1 монета"))
                        shift.ReturnCrate();
                    break;
                case Phase.Give:
                    Label("Выдача", heading);
                    Label("Банка готова. Передай её заказчику и прочитай отзыв.", body);
                    if (Button("Выдать банку"))
                        shift.Give();
                    break;
                case Phase.Receipt:
                    DrawReceipt();
                    break;
                case Phase.Summary:
                    DrawSummary();
                    break;
            }
        }

        void DrawNote()
        {
            var order = shift.Ticket;
            if (shift.Number == 1)
                Label(Mentor, body);
            if (order.deliveryLate && shift.Number == 2)
                Label("Событие смены. Доставка перца задержалась. Распредели остаток между заказами.", body);
            Label("«" + order.note + "»", body);
            Label("Заливка по записке — " + order.liquid + ".", body);
            Label($"За отличный заказ — {order.fee} монет.", small);
            if (Button("Принять заказ"))
                shift.Accept();
        }

        void DrawRecipe()
        {
            var order = shift.Ticket;
            Label("Тетрадь рецептов", heading);
            Label(order.note, body);
            Label("Выбери добавку. Один острый рецепт расходует один перец.", small);
            if (Button("Мягкий • без перца"))
                shift.Choose(false);
            GUI.enabled = shift.Stock > 0;
            if (Button("Острый • 1 перец"))
                shift.Choose(true);
            GUI.enabled = true;
            if (shift.Rack && shift.Coins >= 2 && Button("Пряный настой • 2 монеты"))
                shift.Infusion();
        }

        void DrawWash()
        {
            Label("2. Промой огурец", heading);
            Label("Удерживай кнопку, пока шкала не заполнится.", body);
            var r = new Rect(18, y, Width - 36, 48);
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && r.Contains(Event.current.mousePosition))
                washing = true;
            GUI.Box(r, "Удерживать под водой", action);
            y += 58;
            Box(new Rect(18, y, Width - 36, 12), Color.gray);
            Box(new Rect(18, y, (Width - 36) * Mathf.Clamp01(washAmount / 1.2f), 12), green);
        }

        void DrawBrine()
        {
            var order = shift.Ticket;
            Label("Выбери заливку", heading);
            Label($"Метка в рецепте {order.saltMin}–{order.saltMax}. Сдвинь ползунок и залей банку.", body);
            Label("Соль " + Mathf.RoundToInt(salt), heading);
            salt = GUI.HorizontalSlider(new Rect(18, y + 8, Width - 36, 28), salt, 0, 100);
            y += 52;
            Label("Клиент просил: " + order.liquid + ".", small);
            liquidIndex = GUI.SelectionGrid(new Rect(18, y, Width - 36, 42), liquidIndex, liquids, 3);
            y += 52;
            if (Button("Залить банку"))
            {
                shift.Pour(Mathf.RoundToInt(salt), liquids[liquidIndex]);
                table.Pour();
            }
        }

        void DrawSeal()
        {
            Label("4. Закатай крышку", heading);
            if (sealStart < 0)
            {
                Label("Зажми левую кнопку на кольце над банкой. Обведи его по часовой стрелке на один оборот. Можно отпустить и продолжить.", body);
                Label(shift.Number == 1 ? "Учебная крышка. Времени сколько угодно." : "После оборота появится шкала. Нажми «Остановить», когда метка войдёт в зелёную зону.", small);
                return;
            }

            Label("Останови крышку в зелёной зоне.", body);
            float t = Time.time - sealStart;
            Box(new Rect(18, y, Width - 36, 20), Color.gray);
            Box(new Rect(18 + (Width - 36) * 1.35f / 2.35f, y, (Width - 36) * .65f / 2.35f, 20), green);
            Box(new Rect(18 + (Width - 36) * Mathf.Clamp01(t / 2.35f) - 2, y - 3, 4, 26), ink);
            y += 44;
            if (Button("Остановить"))
                StopSeal(t >= 1.35f && t <= 2f);
        }

        void DrawReceipt()
        {
            Label(shift.Score == 3 ? "Отличное качество" : shift.Score == 2 ? "Хорошее качество" : "Низкое качество", heading);
            Label((shift.TasteOK ? "Вкус по просьбе. " : "Острота не подошла. ") + (shift.LiquidOK ? "Заливка верная. " : "Выбрана другая заливка. ") + (shift.SaltOK ? "Соли в меру. " : "Соль вне метки. ") + (shift.SealOK ? "Крышка сидит ровно." : "Крышка перекошена."), body);
            Label($"Оплата +{shift.Pay}   •   Репутация +{shift.RepGain}", small);
            if (Button(shift.Number == shift.Count ? "Подвести итоги" : "Следующая записка"))
            {
                shift.Next();
                if (shift.Stage != Phase.Summary)
                    NewJar();
            }
        }

        void DrawSummary()
        {
            Label($"Заказов выдано {shift.Count}. За банки получено {shift.DayPay} монет.", body);
            if (!shift.Rack && shift.Coins >= 6 && Button("Купить полку специй • 6 монет"))
                shift.Upgrade();
            if (shift.Rack)
                Label("Открыт пряный настой. Завтра на полке два перца, стерилизация быстрее.", body);
            if (Button("Открыть следующую смену"))
            {
                shift.NewDay();
                NewJar();
            }

            if (Button("В главное меню"))
                SceneManager.LoadScene("VectorMenu");
        }
    }
}
