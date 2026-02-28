// =============================================================================
// File: Chart_Wrapper.js
// Location: /wwwroot/js/Chart_Wrapper.js
// Purpose: Supporting functions for Chart_Wrapper.cshtml
// =============================================================================

/**
 * Enable/disable the save button based on whether any house tips are pinned.
 * Called after house tip state changes.
 */
function _updateSaveBtn() {
  var btn = document.getElementById('saveHousePosBtn');
  if (btn) btn.disabled = (typeof _pinnedHouses === 'undefined' || _pinnedHouses.size === 0);
}