using System.IO.Compression;
using System.Security;
using System.Text;

/// <summary>Минимальный генератор .docx (Open XML) без внешних библиотек.</summary>
public class Docx
{
    private readonly StringBuilder _body = new();
    private readonly List<(string name, byte[] data)> _images = new();

    private static string Esc(string s) => SecurityElement.Escape(s) ?? "";

    // Текст с выделением **жирным**
    private static string Runs(string text, string extraRpr = "")
    {
        var sb = new StringBuilder();
        var parts = text.Split("**");
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i].Length == 0) continue;
            string rpr = (i % 2 == 1 ? "<w:b/>" : "") + extraRpr;
            sb.Append("<w:r>").Append(rpr.Length > 0 ? $"<w:rPr>{rpr}</w:rPr>" : "")
              .Append("<w:t xml:space=\"preserve\">").Append(Esc(parts[i])).Append("</w:t></w:r>");
        }
        return sb.ToString();
    }

    public void P(string text, string? style = null, string extraPPr = "", string extraRpr = "")
    {
        _body.Append("<w:p><w:pPr>")
             .Append(style != null ? $"<w:pStyle w:val=\"{style}\"/>" : "")
             .Append(extraPPr).Append("</w:pPr>")
             .Append(Runs(text, extraRpr)).Append("</w:p>");
    }

    public void H1(string text) => P(text, "Heading1");
    public void H2(string text) => P(text, "Heading2");
    public void Plain(string text) => P(text, "NoIndent");
    public void Bullet(string text) => P("– " + text, "ListItem");
    public void Bullets(params string[] items) { foreach (var i in items) Bullet(i); }
    public void Caption(string text) => P(text, "FigCaption");
    public void TableCaption(string text) => P(text, "TableCaption");
    public void Code(string line) => P(line.Length == 0 ? " " : line.Replace("\t", "    "), "Code");
    public void PageBreak() => _body.Append("<w:p><w:r><w:br w:type=\"page\"/></w:r></w:p>");
    public void Empty(int count = 1) { for (int i = 0; i < count; i++) P("", "NoIndent"); }

    public void Centered(string text, bool bold = false, int sizeHalfPt = 28) =>
        P(text, "NoIndent", "<w:jc w:val=\"center\"/>", (bold ? "<w:b/>" : "") + $"<w:sz w:val=\"{sizeHalfPt}\"/>");

    public void Toc()
    {
        P("СОДЕРЖАНИЕ", "TOCHeading");
        _body.Append("<w:p><w:pPr><w:pStyle w:val=\"NoIndent\"/></w:pPr>" +
            "<w:r><w:fldChar w:fldCharType=\"begin\" w:dirty=\"true\"/></w:r>" +
            "<w:r><w:instrText xml:space=\"preserve\"> TOC \\o \"1-2\" \\h \\z \\u </w:instrText></w:r>" +
            "<w:r><w:fldChar w:fldCharType=\"separate\"/></w:r>" +
            "<w:r><w:t>Нажмите F9 (или ПКМ → Обновить поле), чтобы сформировать содержание.</w:t></w:r>" +
            "<w:r><w:fldChar w:fldCharType=\"end\"/></w:r></w:p>");
    }

    public void Table(string[] header, List<string[]> rows, int[] widths, int sizeHalfPt = 24)
    {
        int total = 9921;
        int sum = widths.Sum();
        var w = widths.Select(x => x * total / sum).ToArray();
        var sb = _body;
        sb.Append("<w:tbl><w:tblPr><w:tblStyle w:val=\"TableGrid\"/><w:tblW w:w=\"5000\" w:type=\"pct\"/>" +
                  "<w:tblLayout w:type=\"fixed\"/><w:tblCellMar><w:left w:w=\"70\" w:type=\"dxa\"/><w:right w:w=\"70\" w:type=\"dxa\"/></w:tblCellMar></w:tblPr><w:tblGrid>");
        foreach (var x in w) sb.Append($"<w:gridCol w:w=\"{x}\"/>");
        sb.Append("</w:tblGrid>");
        void Row(string[] cells, bool head)
        {
            sb.Append("<w:tr><w:trPr><w:cantSplit/>").Append(head ? "<w:tblHeader/>" : "").Append("</w:trPr>");
            for (int i = 0; i < cells.Length; i++)
            {
                sb.Append($"<w:tc><w:tcPr><w:tcW w:w=\"{w[i]}\" w:type=\"dxa\"/>");
                if (head) sb.Append("<w:shd w:val=\"clear\" w:color=\"auto\" w:fill=\"D9E2F3\"/>");
                sb.Append("<w:vAlign w:val=\"center\"/></w:tcPr>");
                sb.Append("<w:p><w:pPr><w:pStyle w:val=\"TableText\"/>")
                  .Append(head ? "<w:jc w:val=\"center\"/>" : "").Append("</w:pPr>")
                  .Append(Runs(cells[i], (head ? "<w:b/>" : "") + $"<w:sz w:val=\"{sizeHalfPt}\"/>")).Append("</w:p></w:tc>");
            }
            sb.Append("</w:tr>");
        }
        Row(header, true);
        foreach (var r in rows) Row(r, false);
        sb.Append("</w:tbl>");
        P("", "NoIndent");
    }

    public void Image(byte[] png, int pxW, int pxH, double widthCm)
    {
        int n = _images.Count + 1;
        string name = $"image{n}.png";
        _images.Add((name, png));
        long cx = (long)(widthCm * 360000);
        long cy = cx * pxH / pxW;
        _body.Append($"<w:p><w:pPr><w:pStyle w:val=\"NoIndent\"/><w:keepNext/><w:jc w:val=\"center\"/></w:pPr><w:r><w:drawing>" +
            $"<wp:inline distT=\"0\" distB=\"0\" distL=\"0\" distR=\"0\"><wp:extent cx=\"{cx}\" cy=\"{cy}\"/>" +
            $"<wp:docPr id=\"{n}\" name=\"Рисунок {n}\"/>" +
            "<a:graphic xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\">" +
            "<a:graphicData uri=\"http://schemas.openxmlformats.org/drawingml/2006/picture\">" +
            "<pic:pic xmlns:pic=\"http://schemas.openxmlformats.org/drawingml/2006/picture\">" +
            $"<pic:nvPicPr><pic:cNvPr id=\"{n}\" name=\"{name}\"/><pic:cNvPicPr/></pic:nvPicPr>" +
            $"<pic:blipFill><a:blip r:embed=\"rIdImg{n}\"/><a:stretch><a:fillRect/></a:stretch></pic:blipFill>" +
            $"<pic:spPr><a:xfrm><a:off x=\"0\" y=\"0\"/><a:ext cx=\"{cx}\" cy=\"{cy}\"/></a:xfrm><a:prstGeom prst=\"rect\"><a:avLst/></a:prstGeom></pic:spPr>" +
            "</pic:pic></a:graphicData></a:graphic></wp:inline></w:drawing></w:r></w:p>");
    }

    private const string NsDecl =
        "xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\" " +
        "xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\" " +
        "xmlns:wp=\"http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing\"";

    private const string Styles = @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>
<w:styles xmlns:w=""http://schemas.openxmlformats.org/wordprocessingml/2006/main"">
<w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii=""Times New Roman"" w:hAnsi=""Times New Roman"" w:cs=""Times New Roman"" w:eastAsia=""Times New Roman""/><w:sz w:val=""28""/><w:szCs w:val=""28""/><w:lang w:val=""ru-RU""/></w:rPr></w:rPrDefault>
<w:pPrDefault><w:pPr><w:spacing w:after=""0"" w:line=""240"" w:lineRule=""auto""/></w:pPr></w:pPrDefault></w:docDefaults>
<w:style w:type=""paragraph"" w:default=""1"" w:styleId=""Normal""><w:name w:val=""Normal""/><w:qFormat/><w:pPr><w:widowControl/><w:ind w:firstLine=""709""/><w:jc w:val=""both""/></w:pPr></w:style>
<w:style w:type=""paragraph"" w:styleId=""NoIndent""><w:name w:val=""No Indent""/><w:basedOn w:val=""Normal""/><w:qFormat/><w:pPr><w:ind w:firstLine=""0""/></w:pPr></w:style>
<w:style w:type=""paragraph"" w:styleId=""ListItem""><w:name w:val=""List Item""/><w:basedOn w:val=""Normal""/><w:qFormat/><w:pPr><w:ind w:firstLine=""709""/></w:pPr></w:style>
<w:style w:type=""paragraph"" w:styleId=""Heading1""><w:name w:val=""heading 1""/><w:basedOn w:val=""Normal""/><w:next w:val=""Normal""/><w:qFormat/><w:pPr><w:keepNext/><w:pageBreakBefore/><w:spacing w:before=""0"" w:after=""240""/><w:ind w:firstLine=""0""/><w:jc w:val=""center""/><w:outlineLvl w:val=""0""/></w:pPr><w:rPr><w:b/><w:caps/></w:rPr></w:style>
<w:style w:type=""paragraph"" w:styleId=""Heading2""><w:name w:val=""heading 2""/><w:basedOn w:val=""Normal""/><w:next w:val=""Normal""/><w:qFormat/><w:pPr><w:keepNext/><w:spacing w:before=""240"" w:after=""120""/><w:ind w:firstLine=""0""/><w:jc w:val=""center""/><w:outlineLvl w:val=""1""/></w:pPr><w:rPr><w:b/></w:rPr></w:style>
<w:style w:type=""paragraph"" w:styleId=""TOCHeading""><w:name w:val=""TOC Heading""/><w:basedOn w:val=""Normal""/><w:next w:val=""Normal""/><w:pPr><w:pageBreakBefore/><w:spacing w:after=""240""/><w:ind w:firstLine=""0""/><w:jc w:val=""center""/></w:pPr><w:rPr><w:b/></w:rPr></w:style>
<w:style w:type=""paragraph"" w:styleId=""TOC1""><w:name w:val=""toc 1""/><w:basedOn w:val=""Normal""/><w:next w:val=""Normal""/><w:uiPriority w:val=""39""/><w:pPr><w:tabs><w:tab w:val=""right"" w:leader=""dot"" w:pos=""9911""/></w:tabs><w:spacing w:after=""60""/><w:ind w:firstLine=""0""/><w:jc w:val=""left""/></w:pPr></w:style>
<w:style w:type=""paragraph"" w:styleId=""TOC2""><w:name w:val=""toc 2""/><w:basedOn w:val=""Normal""/><w:next w:val=""Normal""/><w:uiPriority w:val=""39""/><w:pPr><w:tabs><w:tab w:val=""right"" w:leader=""dot"" w:pos=""9911""/></w:tabs><w:spacing w:after=""60""/><w:ind w:left=""284"" w:firstLine=""0""/><w:jc w:val=""left""/></w:pPr></w:style>
<w:style w:type=""paragraph"" w:styleId=""FigCaption""><w:name w:val=""Figure Caption""/><w:basedOn w:val=""Normal""/><w:pPr><w:spacing w:before=""60"" w:after=""240""/><w:ind w:firstLine=""0""/><w:jc w:val=""center""/></w:pPr></w:style>
<w:style w:type=""paragraph"" w:styleId=""TableCaption""><w:name w:val=""Table Caption""/><w:basedOn w:val=""Normal""/><w:pPr><w:keepNext/><w:spacing w:before=""120"" w:after=""60""/><w:ind w:firstLine=""0""/><w:jc w:val=""left""/></w:pPr></w:style>
<w:style w:type=""paragraph"" w:styleId=""TableText""><w:name w:val=""Table Text""/><w:basedOn w:val=""Normal""/><w:pPr><w:ind w:firstLine=""0""/><w:jc w:val=""left""/></w:pPr><w:rPr><w:sz w:val=""24""/></w:rPr></w:style>
<w:style w:type=""paragraph"" w:styleId=""Code""><w:name w:val=""Code""/><w:basedOn w:val=""Normal""/><w:pPr><w:keepLines/><w:shd w:val=""clear"" w:color=""auto"" w:fill=""F2F2F2""/><w:ind w:firstLine=""0""/><w:jc w:val=""left""/></w:pPr><w:rPr><w:rFonts w:ascii=""Courier New"" w:hAnsi=""Courier New"" w:cs=""Courier New""/><w:sz w:val=""19""/><w:szCs w:val=""19""/></w:rPr></w:style>
<w:style w:type=""paragraph"" w:styleId=""Footer""><w:name w:val=""footer""/><w:basedOn w:val=""Normal""/><w:pPr><w:ind w:firstLine=""0""/><w:jc w:val=""center""/></w:pPr></w:style>
<w:style w:type=""table"" w:default=""1"" w:styleId=""TableNormal""><w:name w:val=""Normal Table""/><w:tblPr><w:tblInd w:w=""0"" w:type=""dxa""/><w:tblCellMar><w:top w:w=""0"" w:type=""dxa""/><w:left w:w=""108"" w:type=""dxa""/><w:bottom w:w=""0"" w:type=""dxa""/><w:right w:w=""108"" w:type=""dxa""/></w:tblCellMar></w:tblPr></w:style>
<w:style w:type=""table"" w:styleId=""TableGrid""><w:name w:val=""Table Grid""/><w:basedOn w:val=""TableNormal""/><w:tblPr><w:tblBorders><w:top w:val=""single"" w:sz=""4"" w:space=""0"" w:color=""000000""/><w:left w:val=""single"" w:sz=""4"" w:space=""0"" w:color=""000000""/><w:bottom w:val=""single"" w:sz=""4"" w:space=""0"" w:color=""000000""/><w:right w:val=""single"" w:sz=""4"" w:space=""0"" w:color=""000000""/><w:insideH w:val=""single"" w:sz=""4"" w:space=""0"" w:color=""000000""/><w:insideV w:val=""single"" w:sz=""4"" w:space=""0"" w:color=""000000""/></w:tblBorders></w:tblPr></w:style>
</w:styles>";

    public void Save(string path)
    {
        if (File.Exists(path)) File.Delete(path);
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        void Add(string name, string content) => AddBytes(name, new UTF8Encoding(false).GetBytes(content));
        void AddBytes(string name, byte[] data)
        {
            var e = zip.CreateEntry(name);
            using var s = e.Open();
            s.Write(data, 0, data.Length);
        }

        Add("[Content_Types].xml",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
            "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
            "<Default Extension=\"xml\" ContentType=\"application/xml\"/><Default Extension=\"png\" ContentType=\"image/png\"/>" +
            "<Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/>" +
            "<Override PartName=\"/word/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml\"/>" +
            "<Override PartName=\"/word/settings.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.settings+xml\"/>" +
            "<Override PartName=\"/word/footer1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.footer+xml\"/>" +
            "<Override PartName=\"/word/footer2.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.footer+xml\"/></Types>");

        Add("_rels/.rels",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/></Relationships>");

        var rels = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rIdSt\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" +
            "<Relationship Id=\"rIdSe\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/settings\" Target=\"settings.xml\"/>" +
            "<Relationship Id=\"rIdF1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/footer\" Target=\"footer1.xml\"/>" +
            "<Relationship Id=\"rIdF2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/footer\" Target=\"footer2.xml\"/>");
        for (int i = 1; i <= _images.Count; i++)
            rels.Append($"<Relationship Id=\"rIdImg{i}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/image\" Target=\"media/{_images[i - 1].name}\"/>");
        rels.Append("</Relationships>");
        Add("word/_rels/document.xml.rels", rels.ToString());

        Add("word/styles.xml", Styles);
        Add("word/settings.xml",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><w:settings xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\">" +
            "<w:updateFields w:val=\"true\"/><w:autoHyphenation w:val=\"false\"/><w:compat><w:compatSetting w:name=\"compatibilityMode\" w:uri=\"http://schemas.microsoft.com/office/word\" w:val=\"15\"/></w:compat></w:settings>");

        Add("word/footer1.xml",
            $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><w:ftr {NsDecl}><w:p><w:pPr><w:pStyle w:val=\"Footer\"/></w:pPr>" +
            "<w:r><w:fldChar w:fldCharType=\"begin\"/></w:r><w:r><w:instrText xml:space=\"preserve\"> PAGE </w:instrText></w:r>" +
            "<w:r><w:fldChar w:fldCharType=\"separate\"/></w:r><w:r><w:t>2</w:t></w:r><w:r><w:fldChar w:fldCharType=\"end\"/></w:r></w:p></w:ftr>");
        Add("word/footer2.xml",
            $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><w:ftr {NsDecl}><w:p><w:pPr><w:pStyle w:val=\"Footer\"/></w:pPr></w:p></w:ftr>");

        Add("word/document.xml",
            $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><w:document {NsDecl}><w:body>{_body}" +
            "<w:sectPr><w:footerReference w:type=\"default\" r:id=\"rIdF1\"/><w:footerReference w:type=\"first\" r:id=\"rIdF2\"/>" +
            "<w:pgSz w:w=\"11906\" w:h=\"16838\"/><w:pgMar w:top=\"851\" w:right=\"567\" w:bottom=\"1134\" w:left=\"1418\" w:header=\"426\" w:footer=\"567\" w:gutter=\"0\"/><w:titlePg/></w:sectPr>" +
            "</w:body></w:document>");

        foreach (var (name, data) in _images) AddBytes("word/media/" + name, data);
    }
}

