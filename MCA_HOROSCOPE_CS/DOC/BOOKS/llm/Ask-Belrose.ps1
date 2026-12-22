param(
    [Parameter(Mandatory = $true)]
    [string]$Question,
    [int]$TopK = 5,
    [string]$Model = "mca-astro:latest",
    [string]$EmbedModel = "nomic-embed-text",
    [string]$OllamaBaseUrl = "http://192.168.4.40:11434",
    [string]$EmbeddingsPath = "D:\GIT\GIT-PROJECTS\WEB\WWWROOT\MCA_HOROSCOPE_CS\DOC\BOOKS\llm\LLM_Belrose_HDPA_v3_embeddings.jsonl"
)

function Get-CosineSimilarity {
    param([double[]]$A, [double[]]$B)
    $dot = 0.0; $normA = 0.0; $normB = 0.0
    for ($i = 0; $i -lt $A.Length; $i++) {
        $dot += $A[$i] * $B[$i]
        $normA += $A[$i] * $A[$i]
        $normB += $B[$i] * $B[$i]
    }
    if ($normA -eq 0 -or $normB -eq 0) { return 0.0 }
    return $dot / ([Math]::Sqrt($normA) * [Math]::Sqrt($normB))
}

$embedPayload = @{ model = $EmbedModel; prompt = $Question } | ConvertTo-Json
$qEmbedRes = Invoke-RestMethod -Uri "$OllamaBaseUrl/api/embeddings" -Method Post -Body ([System.Text.Encoding]::UTF8.GetBytes($embedPayload)) -ContentType "application/json; charset=utf-8" -TimeoutSec 30
[double[]]$qVec = $qEmbedRes.embedding

$lines = [System.IO.File]::ReadAllLines($EmbeddingsPath, [System.Text.Encoding]::UTF8)
$scored = foreach ($line in $lines) {
    if ([string]::IsNullOrWhiteSpace($line)) { continue }
    $obj = $line | ConvertFrom-Json
    $sim = Get-CosineSimilarity -A $qVec -B ([double[]]$obj.embedding)
    [PSCustomObject]@{
        Score = $sim
        Chunk = $obj
    }
}

$top = $scored | Sort-Object Score -Descending | Select-Object -First $TopK

$contextParts = foreach ($item in $top) {
    $c = $item.Chunk
    "[Belrose p.$($c.book_page_start)-$($c.book_page_end), chunk $($c.chunk_id), score $([Math]::Round($item.Score, 3))]`n$($c.text)"
}
$context = $contextParts -join "`n`n---`n`n"

$systemPrompt = @"
Je bent het empirische astrologie-model (mca-astro). Beantwoord de vraag in het Nederlands.
Gebruik UITSLUITEND de onderstaande passages uit het Belrose-werk als broncontext.
Verwijs naar de paginanummers waar relevant en verzin niets buiten de gegeven context.

BRONCONTEXT (Belrose):
$context
"@

$chatPayload = @{
    model = $Model
    stream = $false
    messages = @(
        @{ role = "system"; content = $systemPrompt },
        @{ role = "user"; content = $Question }
    )
} | ConvertTo-Json -Depth 5

$response = Invoke-RestMethod -Uri "$OllamaBaseUrl/api/chat" -Method Post -Body ([System.Text.Encoding]::UTF8.GetBytes($chatPayload)) -ContentType "application/json; charset=utf-8" -TimeoutSec 120
Write-Output $response.message.content
