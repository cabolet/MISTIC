# Voortgang MCA_HOROSCOPE_CS — 2026-12-17 / 2026-12-18

## SQL & AST Knowledge Views (`MCA_HOROSCOPE_SQL`)
- `[AST].[vie_AST_Aspects_Complete]` bijgewerkt (`AST_AOR_ID`, `AST_AOR_OrbMajor`, `AST_AOR_OrbMinor`).
- `[AST].[vie_AST_IPC_InterpretationPlanetSign_Complete]` hernoemd van `vie_AST_InterpretationPlanetSign_Complete` met `IPC_`-prefix op alle kolommen en `OUTER APPLY` fix op `POC`.
- `[HOR].[fun_HOR_ASC_GetAspectsFromCache]` collation-conflict opgelost (`COLLATE DATABASE_DEFAULT`).
- 6 nieuwe leesbare `AST`-views aangemaakt in `CREATESTRUCTURE\VIE\`:
  - `AST.vie_AST_PPI_PlanetProperties_Complete` (`PPI_`)
  - `AST.vie_AST_ZAR_ZodiacAspectRelation_Complete` (`ZAR_`)
  - `AST.vie_AST_IPA_InterpretationPlanetAspect_Complete` (`IPA_`)
  - `AST.vie_AST_PSR_PlanetSignRulers_Complete` (`PSR_`)
  - `AST.vie_AST_SGN_SignDetails_Complete` (`SGN_`)
  - `AST.vie_AST_POC_PlanetOrb_Complete` (`POC_`)
- `CREATESCRIPT\SEED_LLM_DSP_Astro_NL.sql` aangemaakt en gedraaid: **886** Nederlandse astrologie-trainingsparen (`AST_Knowledge_NL`) in `[HOR].[tbl_HOR_LLM_DSP_DatasetPairs]`.

## Architectuurafspraak & Web App (`/AI`)
- Architectuurafspraak vastgelegd in `Astro_FineTuning_Roadmap.md` en `LIVE_PROJECT_STATUS.md`: gescheiden domeinmodellen (`mca-astro`, `mca-iching`, later `mca-tarot`) + C# RAG via `nomic-embed-text` en gelaagde synthese (incl. Bioritme).
- `/AI` (*Input Data*, `Index.cshtml(.cs)`): `SelectedSourceId` bron-filter (`HOR.tbl_HOR_LLM_SRC_Sources`), directe exportnaam `Export_<Bron>.jsonl` en sortering van `.jsonl`-bestanden op nieuwste bestand eerst (`LastWriteTimeUtc`).
- Release-build gepubliceerd en gestaged naar `D:\PUBLISH\MISTIC_SHARED` en `\\win2022\MCA-DEPLOY\MCA-ASTRO\bundle`.

## 2026-12-19 — Rack, Telemetry & Responsive CSS
- LXC `103` (`llm-astrology`) vastgezet op statisch IP `192.168.4.40/22` + `nvidia-uvm-init.service` geconfigureerd vóór `pve-guests.service` (boot-proof GPU passthrough).
- `pve-telemetry.service` op `proxmoxmini` (`:9109/telemetry`) + **Hardware & Temperaturen** kaart in `ServerStatus.cshtml(.cs)` (CPU, iGPU, DDR5 RAM, NVMe SSD's incl. 2TB Samsung 990 PRO, RTX 5060 Ti).
- `Global_Layout.css`: responsive gemaakt voor 17" laptops (`@media (max-width: 1440px)`, `flex-wrap`, `min-width: 0`, gecentreerde `.logon-container`) en nieuwe Release-deploy gestaged naar `win2022`.
- `SecurityHelper.CanAccessRadix`: case-insensitive `URD_User` check + Admin-toegang doorgevoerd op alle 10 radix/chart/delete-pagina's (oplossing voor `Nandir@cabolet.com` vs `nandir@cabolet.com`), en nieuwe Release-deploy gestaged naar `win2022`.
