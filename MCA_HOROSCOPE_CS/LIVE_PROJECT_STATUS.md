# Live Project Status — MCA_HOROSCOPE_CS

**Laatst bijgewerkt:** 2026-12-18

## 1. Huidige Functionele Status
- **Productie / Staging:** Release build gepubliceerd naar `D:\PUBLISH\MISTIC_SHARED` en gestaged naar `\\win2022\MCA-DEPLOY\MCA-ASTRO\bundle` (incl. `SelectedSourceId` bron-filter in `/AI`).
- **AI-Module (`/AI` & `/AI/Chat`):** Volledig operationeel voor Admin-gebruikers:
  - `Input Data` (SQL/File import + `SelectedSourceId` bron-filter → `\\localhost\LLM_Data` → `192.168.4.40:7861`)
  - `Fine Tuning` → `Merge` → `Export to Ollama` (automatische `Q4_K_M` GGUF-conversie)
  - `Chat & Testen` met `HOR.tbl_HOR_CRE_ChatTResults` (per gebruiker via `CRE_URD_ID`), `HOR.tbl_HOR_LLM_PFM_PromptFormats`, Output Taal dropdown (`SelectedOutputLanguageId`), Live GPU/Token-popup, en Radix Chart/Planets/Aspects Wizard.
- **Admin Tools → Members (`/FRAMESET/CONTENT/ADMINTOOLS/Members`):**
  - Ledenbeheer (toevoegen, bewerken, verwijderen, wachtwoord als `******`, bescherming laatste actieve Admin), LCM Form `11` / Card `33`, en paginarechten per niet-admin gebruiker (`[KAB].[tbl_KAB_UPA_UserPageAccess]`) toegepast in `_HeaderNav.cshtml`.
- **AI-Server (`proxmoxmini` → LXC `103` `llm-astrology`, `192.168.4.40`):**
  - **RTX 5060 Ti 16GB** aangesloten via **OCuLink** (`Driver 595.71.05`, `CUDA 13.2`), LXC `103` disk uitgebreid naar `400 GiB` (`HF_HUB_DISABLE_XET=1`).
  - **Ollama `0.40.21`** (CUDA Docker met `--gpus all`) op poort `11434` (`43,5 tokens/sec`, laadtijd `8,3s`).
  - **LLaMA-Factory WebUI** op poort `7860` + **`llm-bridge.service`** op poort `7861`.
  - Actieve modellen in Ollama: `mca-astro:latest` (`Qwen2.5-14B-Instruct` + QLoRA `mca_astro_ast_v1` op 886 `AST_Knowledge_NL` paren), `mca-iching:latest`, `nomic-embed-text:latest`.

## 2. Waar we gebleven zijn
- 6 nieuwe leesbare `AST`-views gebouwd en `SEED_LLM_DSP_Astro_NL.sql` gedraaid (**886** Nederlandse paren).
- `mca-astro:latest` (14B) getraind (25m47s), gemerged (8 shards) en geëxporteerd naar Ollama.
- Proxmox backups ingericht op 500 GB schijf; 2TB Samsung 990 PRO NVMe SSD besteld voor inbouw morgen.

## 3. Directe Volgende Stappen
1. `mca-astro:latest` (14B) inhoudelijk testen in `/AI/Chat` (Chart Wizard + `AST`-regels).
2. 2TB Samsung 990 PRO NVMe SSD inbouwen / toevoegen aan `proxmoxmini`.
3. **C# RAG & Gelaagde Synthese (architectuurafspraak):** C# haalt in `/AI/Chat` & Horoscope via `nomic-embed-text` relevante boekpassages (RAG, bijv. `LLM_Belrose_HDPA_v3_embeddings.jsonl`) + optioneel I Ching, Tarot en Bioritme-context op bij de prompt, terwijl de fine-tuned modellen per domein gescheiden blijven (`mca-astro`, `mca-iching`, later `mca-tarot`).
4. Optioneel: `Merge`-pagina automatisch het juiste `BaseModel` uit `adapter_config.json` laten uitlezen + extra antwoordformatten in `[HOR].[tbl_HOR_LLM_PFM_PromptFormats]`.

## 4. Machine & Omgeving
- **Ontwikkel-PC (`W11-MIKE-10`):** Visual Studio localhost (`https://localhost:59850`), lokale share `\\localhost\LLM_Data`.
- **Database & IIS (`win2022`):** `win2022\sql25` (`MCA_HOROSCOPE_CS`, `MCA_ICHING_CS`, `LCM_MISTIC`), deploy share `\\win2022\MCA-DEPLOY\MCA-ASTRO\bundle`, lokale share `\\localhost\LLM_Data`.
- **Proxmox AI Node (`192.168.4.128` / LXC `103` `192.168.4.40`):** `proxmoxmini` met RTX 5060 Ti 16GB via OCuLink.
