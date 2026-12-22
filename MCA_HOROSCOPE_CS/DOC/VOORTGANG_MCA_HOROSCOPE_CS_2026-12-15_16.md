# Voortgang & Bespreking — MCA_HOROSCOPE_CS (15–16 december 2026)

## 1. Overzicht van gerealiseerde functionaliteit

### 1.1 Hardware & AI-Infrastructuur (`proxmoxmini` & LXC `103` `llm-astrology`, `192.168.4.40`)
- **ASUS DUAL GeForce RTX 5060 Ti OC 16G:** Aangesloten op `proxmoxmini` (eerst via USB4 met `bolt`, daarna definitief omgezet naar **OCuLink** voor 64 Gb/s PCIe 4.0 x4 doorvoer en stabiele reboots).
- **NVIDIA Driver & LXC Passthrough:** Open kernel module driver `595.71.05` (CUDA `13.2`) geïnstalleerd op `proxmoxmini`; `/etc/modules-load.d/nvidia.conf` (`nvidia`, `nvidia-uvm`) toegevoegd; `/dev/nvidia*` doorgestuurd naar LXC `103` en `nvidia-container-toolkit` (`no-cgroups = true`) geconfigureerd.
- **Ollama Upgrade (`ollama/ollama:latest` `0.40.21`):** De oude `ollama/ollama:rocm` container vervangen door de NVIDIA CUDA-versie (`--gpus all`, met `-v llm_ollama_data:/root/.ollama -v /opt/models:/opt/models`).
  - Chat-snelheid van `mca-astro:latest` steeg van **8,7 tokens/sec** (`127s`) naar **43,5 tokens/sec** (`~24–28s`, laadtijd `8,3s` via OCuLink).
  - Losse `qwen2.5:3b`, `7b`, `14b` tags uit Ollama opgeruimd; `mca-astro:latest` en `nomic-embed-text:latest` behouden.
- **LLaMA-Factory & Bridge (`llm-bridge.service` op poort `7861`):**
  - PyTorch `2.11.0+cu128` + `LLaMA-Factory` + `bitsandbytes` geïnstalleerd in `/opt/llama-venv`.
  - `llm_bridge.py` ingericht voor `/upload-dataset`, `/status` (incl. `duration_sec`), `/finetune`, `/merge` en `/export-ollama` (automatische GGUF `Q4_K_M` conversie via `ghcr.io/ggml-org/llama.cpp:full` + `tokenizer_config.json` fix voor `transformers 5.x` + `docker exec ollama ollama create`).

### 1.2 SQL & LCM-registratie (`MISTIC_SQL`)
- `SEED_LCM_FRM10_AI.sql` — Form `10` (`AI_Manager`), Cards `26..31` (`AI_Navigation`, `AI_InputData`, `AI_FineTuning`, `AI_Merge`, `AI_ExportOllama`, `AI_Chat`) en EN/NL-labels in `LCM_MISTIC`.
- `prc_LLM_Functionaliteit.sql` — Stored procedure met `@iMethod`.
- Tabellen in `MCA_HOROSCOPE_CS\CREATESTRUCTURE\TAB\`:
  - `tbl_LLM_SRC_Sources.sql`
  - `tbl_LLM_DSP_DatasetPairs.sql`
  - `tbl_LLM_RUN_TrainingRuns.sql`
  - `tbl_CRE_ChatTResults.sql` (opgeslagen AI-chatgesprekken)
  - `tbl_LLM_PFM_PromptFormats.sql` (herbruikbare `system`-prompts / antwoordformatten)
- `SEED_LLM_DSP_IChing_NL.sql` — 256 I Ching (NL, Frank Cabolet) trainingsparen geëxporteerd uit `MCA_ICHING_CS.ICH.tbl_ICH_HXT_HexagramText` (`HXT_LNG_ID = 2`). Hexagram 53 aangevuld (`Ontwikkeling op geleidelijke wijze.`).

### 1.3 Nieuwe AI-Module in `MCA_Shared` & `MCA_HOROSCOPE_CS`
- **Header & Left Nav:** Admin-knop `AI` in `_HeaderNav.cshtml`, sectie `"AI"` in `_Global_Layout.cshtml`, en `Pages/FRAMESET/LEFT_NAV/LN_AI.cshtml`.
- **AI Beheer (`Pages/AI/Index.cshtml(.cs)`):**
  - **Input Data:** Upload (PDF/Word/Excel/JSONL) en **Import from Database** (Server, Database, Username, Password, Table/View, WHERE-filter, Instruction/Output-kolom), Dataset Preview met HTML-stripping, **Export .jsonl** naar `\\localhost\LLM_Data` (+ browser download), en **Send to llm_astrology (192.168.4.40)**.
  - **Fine Tuning / Merge / Export to Ollama:** Volledige aansturing van `192.168.4.40:7861` met geanimeerde voortgangsbalk, live console-log en tijdsduurweergave (`Duur: Xm YYs`).
  - Eerste volledige end-to-end test afgerond: I Ching (NL) dataset getraind (`3 epochs`, `17m 28s`, `loss 2.5811`), gemerged (`mca_astro_iching-merged`) en geëxporteerd naar `mca-iching:latest` in Ollama.
- **AI Chat & Model Test (`Pages/AI/Chat.cshtml(.cs)`):**
  - Opgeslagen chats links (met `⋮`-menu voor **Edit** en **Delete**), doorlopende conversaties in `tbl_CRE_ChatTResults`, reactietijdmeting (`⏱ ...s`), rood bezig-blokje in invoerveld, en automatische websitetaal-koppeling (`LcmService.ResolveLanguageId`).
  - **Format-dropdown** vanuit `dbo.tbl_LLM_PFM_PromptFormats` (standaard `Objecten -> Aspecten (Strikt)`).
  - **Live GPU / Voortgang** toggle-popup (onthouden in `localStorage`) met VRAM-balk, actieve modellen, en geschat tokenverbruik + waarschuwing bij `>= 80%` context.
  - **Radix Wizard koppeling:** Radix-dropdown + **Open Chart Popup (Wizard)** opent `Chart_Wrapper.cshtml`; klikken op rijen in de externe **Planets/Houses** en **Aspects** popups bouwt automatisch de volledige Nederlandse vraagtekst op in `/AI/Chat` via `BroadcastChannel` / `localStorage`.

### 1.4 Deploy Staging
- Release build (`MCA_Kaballa_CS_DEV.sln`) gepubliceerd naar `D:\PUBLISH\MISTIC_SHARED` en gestaged naar `\\win2022\MCA-DEPLOY\MCA-ASTRO\bundle`.
- `/AI/Chat`: `SelectedOutputLanguageId` dropdown toegevoegd (standaard gelijk aan `header_nav` taal, met strikte taalinstructie aan begin/einde van system-prompt en user-suffix).
- `Admin Tools -> Members`: Onderhoudspagina gebouwd (`Members.cshtml(.cs)`) op basis van LCM (`FRM_ID = 11`, `CRD_ID = 33`), met volledig brede tabel, `+ Nieuwe gebruiker`, compacte SVG-actieknoppen (pennetje / prullenbak) en paginarechten (`[KAB].[tbl_KAB_UPA_UserPageAccess]` + `PageAccessService` in `_HeaderNav.cshtml`).
- Nieuwe Release-deploy gestaged naar `D:\PUBLISH\MISTIC_SHARED` en `\\win2022\MCA-DEPLOY\MCA-ASTRO\bundle`.
- `Admin Tools -> Members`: Beveiliging toegevoegd zodat de laatste actieve Admin niet kan worden verwijderd, gedegradeerd of geblokkeerd (`IsLastActiveAdminAsync` + LCM label `#23`); hernieuwde Release-deploy gestaged naar `D:\PUBLISH\MISTIC_SHARED` en `\\win2022\MCA-DEPLOY\MCA-ASTRO\bundle`.
- Chathistorie per gebruiker via `CRE_URD_ID` (FK naar `[HOR].[tbl_HOR_URD_UserRadixData]`); alle nieuwe AI/Chat/CAR tabellen omgezet naar `[HOR].[tbl_HOR_*]` (`MIGRATE_LLM_Tables_To_HOR_Schema.sql` + `CHECK_Table_Dependencies_SP_FN.sql`) en nieuwe Release-deploy gestaged.
