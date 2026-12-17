using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security;
using System.Text;
using System.Xml;

namespace курсовая1
{
    public class ExportOrder
    {
        public int Number { get; set; }
        public DateTime CreatedAt { get; set; }
        public string ClientName { get; set; }
        public string Login { get; set; }
        public string Address { get; set; }
        public decimal Total { get; set; }
        public List<ExportItem> Items { get; set; } = new List<ExportItem>();
    }

    public class ExportItem
    {
        public string Name { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
    }

    public static class ExcelExporter
    {
        private const int Plain = 0, Header = 1, DateTimeStyle = 2, Money = 3, Date = 4, Bold = 5, BoldMoney = 6, Wrap = 7;

        private const string Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private const string Rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

        public static void Export(string path, List<ExportOrder> orders)
        {
            var sheets = new[] { BuildOrders(orders), BuildItems(orders), BuildRevenue(orders) };
            var names = new[] { "Заказы", "Состав заказов", "Выручка" };

            string temp = path + ".tmp";
            try
            {
                using (var stream = new FileStream(temp, FileMode.Create))
                using (var zip = new ZipArchive(stream, ZipArchiveMode.Create))
                {
                    var types = new StringBuilder("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                        "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                        "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                        "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
                        "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>");
                    var book = new StringBuilder("<workbook xmlns=\"" + Main + "\" xmlns:r=\"" + Rel + "\"><sheets>");
                    var rels = new StringBuilder("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");

                    for (int i = 0; i < sheets.Length; i++)
                    {
                        int n = i + 1;
                        types.Append("<Override PartName=\"/xl/worksheets/sheet" + n + ".xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>");
                        book.Append("<sheet name=\"" + names[i] + "\" sheetId=\"" + n + "\" r:id=\"rId" + n + "\"/>");
                        rels.Append("<Relationship Id=\"rId" + n + "\" Type=\"" + Rel + "/worksheet\" Target=\"worksheets/sheet" + n + ".xml\"/>");
                        Write(zip, "xl/worksheets/sheet" + n + ".xml", sheets[i]);
                    }

                    rels.Append("<Relationship Id=\"rId4\" Type=\"" + Rel + "/styles\" Target=\"styles.xml\"/></Relationships>");
                    book.Append("</sheets><calcPr fullCalcOnLoad=\"1\"/></workbook>");
                    types.Append("</Types>");

                    Write(zip, "[Content_Types].xml", types.ToString());
                    Write(zip, "_rels/.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                        "<Relationship Id=\"rId1\" Type=\"" + Rel + "/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
                    Write(zip, "xl/workbook.xml", book.ToString());
                    Write(zip, "xl/_rels/workbook.xml.rels", rels.ToString());
                    Write(zip, "xl/styles.xml", Styles());
                }

                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }

        private static string BuildOrders(List<ExportOrder> orders)
        {
            var rows = new List<string[]>
            {
                Titles("№ заказа", "Дата и время", "Клиент", "Логин", "Адрес доставки", "Состав заказа", "Кол-во порций", "Сумма")
            };
            foreach (var o in orders)
            {
                string composition = string.Join("; ", o.Items.Select(i => i.Name + " × " + i.Quantity));
                rows.Add(new[]
                {
                    Number(o.Number), Number(o.CreatedAt.ToOADate(), DateTimeStyle),
                    Text(o.ClientName), Text(o.Login), Text(o.Address, Wrap), Text(composition, Wrap),
                    Number(o.Items.Sum(i => i.Quantity)), Number(o.Total, Money)
                });
            }
            return Sheet(rows, new[] { 12, 19, 22, 16, 38, 50, 15, 16 }, true);
        }

        private static string BuildItems(List<ExportOrder> orders)
        {
            var rows = new List<string[]>
            {
                Titles("№ заказа", "Дата и время", "Клиент", "Логин", "Блюдо", "Цена", "Количество", "Сумма")
            };
            foreach (var o in orders)
                foreach (var i in o.Items)
                {
                    int r = rows.Count + 1;
                    rows.Add(new[]
                    {
                        Number(o.Number), Number(o.CreatedAt.ToOADate(), DateTimeStyle),
                        Text(o.ClientName), Text(o.Login), Text(i.Name),
                        Number(i.Price, Money), Number(i.Quantity),
                        Formula("F" + r + "*G" + r, i.Price * i.Quantity, Money)
                    });
                }
            return Sheet(rows, new[] { 12, 19, 22, 16, 26, 14, 14, 16 }, true);
        }

        private static string BuildRevenue(List<ExportOrder> orders)
        {
            var rows = new List<string[]> { Titles("Дата", "Количество заказов", "Выручка") };
            int last = orders.Count + 1;
            string dates = "'Заказы'!$B$2:$B$" + last;
            string sums = "'Заказы'!$H$2:$H$" + last;

            foreach (var day in orders.GroupBy(o => o.CreatedAt.Date).OrderBy(g => g.Key))
            {
                int r = rows.Count + 1;
                string criteria = dates + ",\">=\"&A" + r + "," + dates + ",\"<\"&(A" + r + "+1)";
                rows.Add(new[]
                {
                    Number(day.Key.ToOADate(), Date),
                    Formula("COUNTIFS(" + criteria + ")", day.Count(), Plain),
                    Formula("SUMIFS(" + sums + "," + criteria + ")", day.Sum(o => o.Total), Money)
                });
            }

            int end = rows.Count;
            rows.Add(orders.Count == 0
                ? new[] { Text("Итого", Bold), Number(0, Bold), Number(0, BoldMoney) }
                : new[]
                {
                    Text("Итого", Bold),
                    Formula("SUM(B2:B" + end + ")", orders.Count, Bold),
                    Formula("SUM(C2:C" + end + ")", orders.Sum(o => o.Total), BoldMoney)
                });
            return Sheet(rows, new[] { 16, 22, 18 }, false);
        }

        private static string[] Titles(params string[] titles)
        {
            return titles.Select(t => Text(t, Header)).ToArray();
        }

        private static string Text(string value, int style = Plain)
        {
            var clean = new string((value ?? "").Where(XmlConvert.IsXmlChar).ToArray());
            var xml = SecurityElement.Escape(clean).Replace("{", "{{").Replace("}", "}}");
            return "<c r=\"{0}\" s=\"" + style + "\" t=\"inlineStr\"><is><t xml:space=\"preserve\">" + xml + "</t></is></c>";
        }

        private static string Number(IFormattable value, int style = Plain)
        {
            return "<c r=\"{0}\" s=\"" + style + "\"><v>" + value.ToString(null, CultureInfo.InvariantCulture) + "</v></c>";
        }

        private static string Formula(string formula, IFormattable cached, int style)
        {
            return "<c r=\"{0}\" s=\"" + style + "\"><f>" + SecurityElement.Escape(formula) + "</f><v>" +
                   cached.ToString(null, CultureInfo.InvariantCulture) + "</v></c>";
        }

        private static string Sheet(List<string[]> rows, int[] widths, bool filter)
        {
            var sb = new StringBuilder("<worksheet xmlns=\"" + Main + "\">" +
                "<sheetViews><sheetView workbookViewId=\"0\"><pane ySplit=\"1\" topLeftCell=\"A2\" activePane=\"bottomLeft\" state=\"frozen\"/></sheetView></sheetViews><cols>");
            for (int c = 0; c < widths.Length; c++)
                sb.Append("<col min=\"" + (c + 1) + "\" max=\"" + (c + 1) + "\" width=\"" + widths[c] + "\" customWidth=\"1\"/>");
            sb.Append("</cols><sheetData>");

            for (int r = 0; r < rows.Count; r++)
            {
                sb.Append("<row r=\"" + (r + 1) + "\">");
                for (int c = 0; c < rows[r].Length; c++)
                    sb.AppendFormat(rows[r][c], ((char)('A' + c)).ToString() + (r + 1));
                sb.Append("</row>");
            }
            sb.Append("</sheetData>");
            if (filter)
                sb.Append("<autoFilter ref=\"A1:" + (char)('A' + widths.Length - 1) + rows.Count + "\"/>");
            sb.Append("<pageMargins left=\"0.5\" right=\"0.5\" top=\"0.75\" bottom=\"0.75\" header=\"0.3\" footer=\"0.3\"/>" +
                "<pageSetup paperSize=\"9\" orientation=\"landscape\"/></worksheet>");
            return sb.ToString();
        }

        private static string Styles()
        {
            Func<int, int, int, string, string> xf = (num, font, fill, extra) =>
                "<xf numFmtId=\"" + num + "\" fontId=\"" + font + "\" fillId=\"" + fill +
                "\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\" applyFont=\"1\" applyFill=\"1\" applyAlignment=\"1\">" +
                "<alignment vertical=\"top\"" + extra + "/></xf>";

            return "<styleSheet xmlns=\"" + Main + "\">" +
                "<numFmts count=\"3\"><numFmt numFmtId=\"164\" formatCode=\"dd.mm.yyyy hh:mm\"/>" +
                "<numFmt numFmtId=\"165\" formatCode=\"#,##0.00\\ &quot;₽&quot;\"/>" +
                "<numFmt numFmtId=\"166\" formatCode=\"dd.mm.yyyy\"/></numFmts>" +
                "<fonts count=\"3\"><font><sz val=\"11\"/><name val=\"Arial\"/></font>" +
                "<font><b/><sz val=\"11\"/><color rgb=\"FFFFFFFF\"/><name val=\"Arial\"/></font>" +
                "<font><b/><sz val=\"11\"/><name val=\"Arial\"/></font></fonts>" +
                "<fills count=\"3\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill>" +
                "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFFF6B35\"/></patternFill></fill></fills>" +
                "<borders count=\"1\"><border/></borders>" +
                "<cellStyleXfs count=\"1\"><xf/></cellStyleXfs><cellXfs count=\"8\">" +
                xf(0, 0, 0, "") + xf(0, 1, 2, " wrapText=\"1\"") + xf(164, 0, 0, " horizontal=\"left\"") + xf(165, 0, 0, "") +
                xf(166, 0, 0, " horizontal=\"left\"") + xf(0, 2, 0, "") + xf(165, 2, 0, "") + xf(0, 0, 0, " wrapText=\"1\"") +
                "</cellXfs><cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles></styleSheet>";
        }

        private static void Write(ZipArchive zip, string name, string content)
        {
            using (var w = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false)))
                w.Write(content);
        }
    }
}
