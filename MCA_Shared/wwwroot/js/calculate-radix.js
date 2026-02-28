// =============================================================================
// Created: 2025-03-09
// File: calculate-radix.js
// Version: 1.0
// Purpose: City search and radix calculation JavaScript for Calculate page
// =============================================================================

console.log('✅ calculate-radix.js loaded - Version 1.0');

let citiesData = [];

// Calculate UT/GMT time from local time, timezone, and DST
function calculateUTTime() {
    const birthTime = document.getElementById('BirthTime').value;
    const timeZone = parseFloat(document.getElementById('TimeZoneOffset').value) || 0;
    const isDST = document.getElementById('IsDST').checked;

    if (!birthTime) {
        document.getElementById('UTTime').value = '';
        return;
    }

    // Parse local time
    const [hours, minutes] = birthTime.split(':').map(Number);
    let utHours = hours - timeZone;

    // Subtract DST offset if active (usually 1 hour)
    if (isDST) {
        utHours -= 1;
    }

    // Handle day overflow
    if (utHours < 0) {
        utHours += 24;
    } else if (utHours >= 24) {
        utHours -= 24;
    }

    // Format as HH:MM
    const utTime = `${String(Math.floor(utHours)).padStart(2, '0')}:${String(minutes).padStart(2, '0')}`;
    document.getElementById('UTTime').value = utTime;
}

// Search for cities
async function searchCities() {
    const searchText = document.getElementById('CitySearchText').value.trim();
    if (!searchText) {
        alert('Voer een stadsnaam in');
        return;
    }

    const birthDate = document.getElementById('BirthDate').value;

    try {
        const response = await fetch(`/api/city/search?cityName=${encodeURIComponent(searchText)}&birthDate=${birthDate}`);
        if (!response.ok) throw new Error('Stad zoeken mislukt');

        citiesData = await response.json();

        // Populate dropdown
        const dropdown = document.getElementById('CityDropdown');
        dropdown.innerHTML = '<option value="0">-- Handmatig invoeren --</option>';

        citiesData.forEach((city, index) => {
            const option = document.createElement('option');
            option.value = city.wcC_ID;

            // Format: "New York, New York, United States (US) - 40.71°N, 74.01°W"
            const latDir = city.lat_NS;
            const lonDir = city.long_EW;
            const latAbs = Math.abs(city.lat).toFixed(2);
            const lonAbs = Math.abs(city.long).toFixed(2);
            const countryCode = (city.isO2 || '??').toUpperCase();

            option.textContent = `${city.displayName} (${countryCode}) - ${latAbs}°${latDir}, ${lonAbs}°${lonDir}`;
            dropdown.appendChild(option);
        });

        if (citiesData.length === 0) {
            alert('Geen steden gevonden');
        } else {
            alert(`${citiesData.length} steden gevonden`);
        }
    } catch (error) {
        console.error('Error searching cities:', error);
        alert('Fout bij zoeken: ' + error.message);
    }
}

// Handle city selection
async function onCitySelected() {
    console.log('[onCitySelected] === CITY SELECTION STARTED ===');

    const dropdown = document.getElementById('CityDropdown');
    const wccId = parseInt(dropdown.value);

    console.log(`[onCitySelected] Dropdown value: ${wccId}`);

    if (wccId === 0) {
        // Manual entry - clear fields
        console.log('[onCitySelected] Manual entry selected (WCC_ID=0) - clearing fields');
        clearLocationFields();
        return;
    }

    // ✅ CHECK IF COORDINATES WERE MANUALLY CHANGED
    console.log('[onCitySelected] Checking if coordinates are manually changed...');
    const isManual = isCurrentlyManual();
    console.log(`[onCitySelected] isManual result: ${isManual}`);

    if (isManual) {
        console.log('[onCitySelected] ⚠️ Manual coordinates detected - showing confirmation popup');

        // Show confirmation popup (NEE is default)
        const userConfirmed = confirm(
            '⚠️ U heeft de coördinaten handmatig aangepast.\n\n' +
            'Wilt u deze wijzigingen overschrijven met de nieuwe stad gegevens?\n\n' +
            '• JA = Overschrijf met nieuwe stad\n' +
            '• NEE = Behoud huidige coördinaten (aanbevolen)'
        );

        console.log(`[onCitySelected] User confirmation result: ${userConfirmed ? 'YES' : 'NO'}`);

        if (!userConfirmed) {
            console.log('[onCitySelected] User chose NO - keeping manual coordinates');

            // Reset dropdown to previous selection (don't change anything)
            dropdown.selectedIndex = 0;

            alert('Coördinaten behouden. Stadskeuze geannuleerd.');
            return; // STOP - don't load city data!
        }

        console.log('[onCitySelected] User chose YES - loading new city data');
    } else {
        console.log('[onCitySelected] No manual changes detected - proceeding with city load');
    }

    const birthDate = document.getElementById('BirthDate').value;
    console.log(`[onCitySelected] Fetching city details for WCC_ID=${wccId}, BirthDate=${birthDate}`);

    try {
        const response = await fetch(`/api/city/details/${wccId}?birthDate=${birthDate}`);
        if (!response.ok) throw new Error('Stad gegevens ophalen mislukt');

        const details = await response.json();
        console.log('[onCitySelected] City details received:', details);

        // Fill form fields
        document.getElementById('CityName').value = details.city;
        document.getElementById('Country').value = details.country;
        document.getElementById('Region').value = details.region || '';

        // Parse DMS strings to separate fields
        parseDMSToFields(details.latDMS, details.lat_NS);
        parseDMSToFields(details.longDMS, details.long_EW);

        document.getElementById('TimeZoneOffset').value = details.standardOffset;

        // DST from database (calculated for specific date and location)
        document.getElementById('IsDST').checked = details.dstOffset > 0;

        // ✅ STORE ORIGINAL WCC COORDINATES (from API response)
        storeOriginalWCCCoordinates(details.lat, details.long);

        // ✅ RESET ManualCoordinate flag (fresh city data loaded)
        updateManualCoordinateDisplay(false);

        // ✅ UPDATE DATABASE INFO FIELDS (if available)
        if (details.wccId) {
            document.getElementById('WCC_ID_Display').value = details.wccId;
        }

        // Calculate UT time
        calculateUTTime();

        console.log('[onCitySelected] === CITY SELECTION COMPLETED SUCCESSFULLY ===');

    } catch (error) {
        console.error('[onCitySelected] Error loading city details:', error);
        alert('Fout bij laden gegevens: ' + error.message);
    }
}

// Clear location fields
function clearLocationFields() {
    document.getElementById('CityName').value = '';
    document.getElementById('Country').value = '';
    document.getElementById('Region').value = '';
    document.getElementById('LatitudeDMS').value = '';
    document.getElementById('LongitudeDMS').value = '';
    document.getElementById('TimeZoneOffset').value = '';
}

// Load Maurice Privé test data
function loadTestData() {
    document.getElementById('BirthDate').value = '1954-02-14';
    document.getElementById('BirthTime').value = '15:48';
    document.getElementById('CitySearchText').value = 'Dusseldorf';

    // Auto-search and select Dusseldorf
    searchCities().then(() => {
        // After search, find and select Dusseldorf
        const dropdown = document.getElementById('CityDropdown');
        for (let i = 0; i < dropdown.options.length; i++) {
            if (dropdown.options[i].textContent.includes('Dusseldorf')) {
                dropdown.selectedIndex = i;
                onCitySelected();
                break;
            }
        }
    });

    document.getElementById('HouseSystemType').value = '1';
    document.getElementById('LanguageCode').value = '2';
    document.getElementById('IsDST').checked = false;
}

// ==============================================================================
// HELPER FUNCTIONS - Coordinate change detection and confirmation
// ==============================================================================

// Helper: Check if ManualCoordinate flag is currently set
function isCurrentlyManual() {
    const displayElement = document.getElementById('ManualCoordinate_Display');
    if (!displayElement) {
        console.warn('[isCurrentlyManual] ManualCoordinate_Display element not found');
        return false;
    }

    // Check if it contains the "JA" (manual) icon
    const isManual = displayElement.innerHTML.includes('✏️ JA');
    console.log(`[isCurrentlyManual] Current status: ${isManual ? 'MANUAL' : 'WCC'}`);
    return isManual;
}

// Store original WCC coordinates when city is selected
function storeOriginalWCCCoordinates(lat, long) {
    const latField = document.getElementById('OriginalWCC_Lat');
    const longField = document.getElementById('OriginalWCC_Long');

    if (!latField || !longField) {
        console.warn('[storeOriginalWCCCoordinates] Original coordinate fields not found');
        return;
    }

    latField.value = lat || 0;
    longField.value = long || 0;
    console.log(`[storeOriginalWCCCoordinates] Stored: Lat=${lat}, Long=${long}`);
}

// Update the ManualCoordinate display (checkbox/icon)
function updateManualCoordinateDisplay(isManual) {
    const displayElement = document.getElementById('ManualCoordinate_Display');
    if (!displayElement) {
        console.warn('[updateManualCoordinateDisplay] ManualCoordinate_Display element not found');
        return;
    }

    if (isManual) {
        displayElement.innerHTML = '<span style="color: #ff6600;" title="Coördinaten zijn handmatig aangepast">✏️ JA</span>';
        console.log('[updateManualCoordinateDisplay] Set to MANUAL (✏️ JA)');
    } else {
        displayElement.innerHTML = '<span style="color: #009900;" title="Coördinaten zijn van WCC lookup">✅ NEE</span>';
        console.log('[updateManualCoordinateDisplay] Set to WCC (✅ NEE)');
    }
}

// Parse DMS string and fill degree/minute/second fields
// Format: "51° 13' 0"" → fills LatDegrees, LatMinutes, LatSeconds (or LongDegrees, etc.)
function parseDMSToFields(dmsString, direction) {
    if (!dmsString) {
        console.warn('[parseDMSToFields] Empty DMS string');
        return;
    }

    // Determine if this is latitude or longitude based on direction
    const isLat = (direction === 'N' || direction === 'S');
    const prefix = isLat ? 'Lat' : 'Long';

    console.log(`[parseDMSToFields] Parsing ${prefix}: "${dmsString}" ${direction}`);

    try {
        // Parse format: "52° 4' 35""
        const cleanDms = dmsString.replace(/"/g, '').trim();

        // Extract degrees
        const degreeMatch = cleanDms.match(/^(-?\d+)°/);
        if (degreeMatch) {
            document.getElementById(prefix + 'Degrees').value = Math.abs(parseInt(degreeMatch[1]));
        }

        // Extract minutes
        const minuteMatch = cleanDms.match(/°\s*(\d+)'/);
        if (minuteMatch) {
            document.getElementById(prefix + 'Minutes').value = parseInt(minuteMatch[1]);
        }

        // Extract seconds
        const secondMatch = cleanDms.match(/'\s*([\d.]+)/);
        if (secondMatch) {
            document.getElementById(prefix + 'Seconds').value = Math.round(parseFloat(secondMatch[1]));
        }

        // Set direction (N/S or E/W)
        document.getElementById(prefix + '_NS').value = direction;
        document.getElementById(prefix + '_EW').value = direction;

        console.log(`[parseDMSToFields] ${prefix} fields filled successfully`);

        // Trigger decimal calculation
        if (typeof calculateDecimalCoordinates === 'function') {
            calculateDecimalCoordinates();
        }

    } catch (error) {
        console.error('[parseDMSToFields] Error parsing DMS:', dmsString, error);
    }
}

