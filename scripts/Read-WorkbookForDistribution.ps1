# Read the sheet names and cell contents produced by our renderer without loading Excel.
param([Parameter(Mandatory)][string]$Path)
$ErrorActionPreference = 'Stop'

function Read-Part([string]$Name) {
    $reader = [IO.StreamReader]::new($zip.GetEntry($Name).Open())
    try { [xml]$reader.ReadToEnd() } finally { $reader.Dispose() }
}

$zip = [IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $Path).Path)
try {
    $strings = (Read-Part 'xl/sharedStrings.xml').sst.si
    $relations = (Read-Part 'xl/_rels/workbook.xml.rels').Relationships.Relationship
    foreach ($sheet in (Read-Part 'xl/workbook.xml').workbook.sheets.sheet) {
        $sheet.name
        $target = ($relations | Where-Object Id -CEQ $sheet.id).Target
        $part = [uri]::new([uri]'file:///xl/workbook.xml', $target).AbsolutePath.TrimStart('/')
        foreach ($row in (Read-Part $part).worksheet.sheetData.row) {
            $cells = foreach ($cell in $row.c) {
                $value = if ($cell.t -eq 's') { $strings[[int]$cell.v].InnerText } else { $cell.v }
                "$($cell.r)=$value"
            }
            $cells -join "`t"
        }
    }
} finally { $zip.Dispose() }
