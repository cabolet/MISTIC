// =============================================================================
// Created: 2025-01-31
// File: chart-renderer.js
// Location: /wwwroot/js/chart-renderer.js
// Purpose: SVG renderer for horoscope chart visualization
//
// STAP 1: Lege radix met 12 equal houses (elk 30°)
//         Fixed orientation: ASC links, MC boven, DESC rechts, IC onder
// =============================================================================

/**
 * Render horoscope chart to SVG element
 * @param {Object} chartData - Chart data from server
 */
function renderHoroscopeChart(chartData) {
    console.log('Rendering horoscope chart...', chartData);
    console.log('chartData properties:', Object.keys(chartData));

    const svg = document.getElementById('horoscopeChart');
    if (!svg) {
        console.error('SVG element #horoscopeChart not found!');
        return;
    }

    // Clear existing content
    svg.innerHTML = '';

    // ✅ Find and copy sprite symbols INTO this SVG so <use> can find them!
    // Find the FIRST SVG in the page that contains <symbol> elements
    const allSvgs = document.querySelectorAll('svg');
    let mainSprite = null;

    for (let s of allSvgs) {
        if (s.querySelector('symbol')) {
            mainSprite = s;
            console.log('✅ Found sprite SVG with symbols');
            break;
        }
    }

    if (mainSprite) {
        const defs = createSVGElement('defs');
        const symbols = mainSprite.querySelectorAll('symbol');
        symbols.forEach(symbol => {
            defs.appendChild(symbol.cloneNode(true));
        });
        svg.appendChild(defs);
        console.log('✅ Copied', symbols.length, 'sprite symbols into chart SVG');
    } else {
        console.error('❌ No sprite SVG with symbols found in page!');
    }

    // ✅ Chart dimensions - OPTIMIZED viewport (wider, less tall)
    const width = 950;   // Wider for horizontal cusp values (ASC/DESC)
    const height = 850;  // Less tall (vertical space not needed as much)
    const centerX = width / 2;   // 475
    const centerY = height / 2;  // 425

    // ✅ Radii for concentric circles
    const radius = {
        outer: 380,        // Zodiac ring outer edge
        zodiacInner: 340,  // Zodiac ring inner edge
        houses: 320,       // House cusps
        planets: 280,      // Planet placement (STAP 2)
        aspects: 180       // Aspect lines inner radius (STAP 3)
    };

    // ✅ STAP 1: Draw background
    drawBackground(svg, centerX, centerY, radius.outer);

    // ✅ STAP 1: Draw zodiac ring met DATABASE data per segment!
    drawZodiacRingFromDatabase(svg, chartData.houses, centerX, centerY, radius.outer, radius.zodiacInner);

    // ✅ STAP 1: Draw INTERCEPTED SIGNS (if any) - orange wedges from outer to central circle
    // Inner radius = 55 (just inside central circle border of 60) to ensure no gap
    const centralCircleRadius = 55;
    drawInterceptedSigns(svg, chartData.houses, centerX, centerY, radius.outer, centralCircleRadius);

    // ✅ STAP 1: Draw 12 house cusps @ 30° intervals TOT BUITENSTE CIRKEL
    drawHouseCusps(svg, chartData.houses, centerX, centerY, radius.outer);

    // ✅ STAP 1: Draw zodiac signs ON TOP of cusps (after drawing cusps!)
    drawZodiacSignsOnCusps(svg, chartData.houses, centerX, centerY, radius.outer, radius.zodiacInner);

    // ✅ STAP 1: Draw centrale cirkel met huisnummers
    drawCentralCircleWithHouseNumbers(svg, chartData.houses, centerX, centerY, 60);

    // ✅ STAP 1: Draw cusp values from DATABASE on each cusp (outside outer circle)
    drawCuspValues(svg, chartData.houses, centerX, centerY, radius.outer, radius.zodiacInner);

    // ✅ Draw degree ruler (360° from 0° Aries)
    drawDegreeRuler(svg, centerX, centerY, radius.outer);

    // ✅ STAP 2: Draw planets with dynamic spacing
    console.log('🪐 PLANET CHECK:', chartData.planets);
    console.log('🪐 Planets exists?', chartData.planets !== undefined);
    console.log('🪐 Planets is array?', Array.isArray(chartData.planets));
    console.log('🪐 Planets length:', chartData.planets?.length);

    if (chartData.planets && chartData.planets.length > 0) {
        console.log('✅ Drawing planets!');
        drawPlanets(svg, chartData.planets, chartData.houses, centerX, centerY, radius.planets, radius.aspects);
    } else {
        console.error('❌ NO PLANETS DATA! chartData.planets =', chartData.planets);
    }

    // STAP 3: Draw aspect lines (komt later!)
}

/**
 * Draw degree ruler circle with 360 tick marks
 * 0° Aries = RIGHT (3 o'clock), count COUNTER-CLOCKWISE
 */
function drawDegreeRuler(svg, cx, cy, startRadius) {
    const outerRadius = startRadius + 30; // Ruler ring: 30px thick
    const tickRadius = startRadius;

    console.log(`=== DRAWING DEGREE RULER (0° Aries = RIGHT, CCW) ===`);

    // Draw outer circle
    const outerCircle = createSVGElement('circle', {
        cx: cx,
        cy: cy,
        r: outerRadius,
        fill: 'none',
        stroke: '#666',
        'stroke-width': 2
    });
    svg.appendChild(outerCircle);

    // Draw inner circle
    const innerCircle = createSVGElement('circle', {
        cx: cx,
        cy: cy,
        r: tickRadius,
        fill: 'none',
        stroke: '#666',
        'stroke-width': 2
    });
    svg.appendChild(innerCircle);

    // Draw 360 tick marks: 0° Aries at LEFT, counter-clockwise
    for (let degree = 0; degree < 360; degree++) {
        // ABSOLUTE: 0° = LEFT (Math.PI), count CCW
        const svgAngle = Math.PI - (degree * Math.PI / 180);

        let tickLength, tickWidth, tickColor;

        if (degree % 30 === 0) {
            // Every 30° (sign boundary) - THICK BLUE
            tickLength = 25;
            tickWidth = 3;
            tickColor = '#0066cc';
        } else if (degree % 10 === 0) {
            // Every 10° - MEDIUM
            tickLength = 15;
            tickWidth = 2;
            tickColor = '#666';
        } else if (degree % 5 === 0) {
            // Every 5° - SMALL
            tickLength = 10;
            tickWidth = 1;
            tickColor = '#999';
        } else {
            // Every 1° - TINY
            tickLength = 5;
            tickWidth = 0.5;
            tickColor = '#ccc';
        }

        const x1 = cx + tickRadius * Math.cos(svgAngle);
        const y1 = cy + tickRadius * Math.sin(svgAngle);
        const x2 = cx + (tickRadius + tickLength) * Math.cos(svgAngle);
        const y2 = cy + (tickRadius + tickLength) * Math.sin(svgAngle);

        const tick = createSVGElement('line', {
            x1: x1,
            y1: y1,
            x2: x2,
            y2: y2,
            stroke: tickColor,
            'stroke-width': tickWidth
        });
        svg.appendChild(tick);

        // Add label every 30° (sign start) - show ABSOLUTE degree from 0° Aries
        if (degree % 30 === 0) {
            const labelRadius = tickRadius + tickLength + 12;
            const labelX = cx + labelRadius * Math.cos(svgAngle);
            const labelY = cy + labelRadius * Math.sin(svgAngle);

            // Get sign symbol (0° = Aries, 30° = Taurus, etc.)
            const signNumber = Math.floor(degree / 30) + 1;
            const signSymbols = ['♈', '♉', '♊', '♋', '♌', '♍', '♎', '♏', '♐', '♑', '♒', '♓'];
            const signSymbol = signSymbols[signNumber - 1];

            const label = createSVGElement('text', {
                x: labelX,
                y: labelY,
                'text-anchor': 'middle',
                'dominant-baseline': 'middle',
                'font-size': 11,
                'font-weight': 'bold',
                fill: '#0066cc'
            });
            label.textContent = `${degree}°`;
            svg.appendChild(label);

            // Add sign symbol slightly further out
            const signLabelRadius = labelRadius + 15;
            const signX = cx + signLabelRadius * Math.cos(svgAngle);
            const signY = cy + signLabelRadius * Math.sin(svgAngle);

            const signLabel = createSVGElement('text', {
                x: signX,
                y: signY,
                'text-anchor': 'middle',
                'dominant-baseline': 'middle',
                'font-size': 16,
                'font-weight': 'bold',
                fill: '#d32f2f'
            });
            signLabel.textContent = signSymbol;
            svg.appendChild(signLabel);
        }
    }

    console.log('✅ Fixed degree ruler: 0° at right, CCW to 359°');
}

/**
 * STAP 1: Draw zodiac ring - STRAK: 2 concentrische cirkels + gekleurde segmenten met rechte lijnen + tekens uit database
 */
function drawZodiacRingFromDatabase(svg, houses, cx, cy, outerRadius, innerRadius) {
    if (!houses || houses.length === 0) return;

    // ✅ Eerst: Teken gekleurde RECHTHOEKIGE segmenten als achtergrond
    houses.forEach(house => {
        const astroAngle = (house.houseNumber - 1) * 30;
        const svgStartDeg = 180 - astroAngle;
        const svgEndDeg = svgStartDeg - 30;

        const startAngle = svgStartDeg * Math.PI / 180;
        const endAngle = svgEndDeg * Math.PI / 180;

        // ✅ STRAK: Rechthoekig segment met rechte lijnen
        const x1_outer = cx + outerRadius * Math.cos(startAngle);
        const y1_outer = cy + outerRadius * Math.sin(startAngle);
        const x2_outer = cx + outerRadius * Math.cos(endAngle);
        const y2_outer = cy + outerRadius * Math.sin(endAngle);
        const x1_inner = cx + innerRadius * Math.cos(startAngle);
        const y1_inner = cy + innerRadius * Math.sin(startAngle);
        const x2_inner = cx + innerRadius * Math.cos(endAngle);
        const y2_inner = cy + innerRadius * Math.sin(endAngle);

        // Element kleur op basis van teken
        const color = getElementColorForSign(house.signSymbol);

        // Path met RECHTE lijnen en gebogen rand alleen aan outer/inner cirkel
        const path = [
            'M', x1_outer, y1_outer,
            'A', outerRadius, outerRadius, 0, 0, 0, x2_outer, y2_outer, // Outer arc (counter-clockwise)
            'L', x2_inner, y2_inner, // Rechte lijn naar inner
            'A', innerRadius, innerRadius, 0, 0, 1, x1_inner, y1_inner, // Inner arc (clockwise)
            'Z'
        ].join(' ');

        const segment = createSVGElement('path', {
            d: path,
            fill: color,
            stroke: '#999',
            'stroke-width': 0.5
        });
        svg.appendChild(segment);
    });

    // ✅ Dan: Outer cirkel border
    const outerCircle = createSVGElement('circle', {
        cx: cx,
        cy: cy,
        r: outerRadius,
        fill: 'none',
        stroke: '#333',
        'stroke-width': 2
    });
    svg.appendChild(outerCircle);

    // ✅ Dan: Inner cirkel border
    const innerCircle = createSVGElement('circle', {
        cx: cx,
        cy: cy,
        r: innerRadius,
        fill: 'none',
        stroke: '#333',
        'stroke-width': 1
    });
    svg.appendChild(innerCircle);
}

/**
 * STAP 1: Draw background circle
 */
function drawBackground(svg, cx, cy, radius) {
    const bg = createSVGElement('circle', {
        cx: cx,
        cy: cy,
        r: radius,
        fill: '#fefef8',
        stroke: '#333',
        'stroke-width': 2
    });
    svg.appendChild(bg);
}

/**
 * STAP 1: Draw zodiac ring (VAST @ 30° elk met colored arcs)
 */
function drawZodiacRing(svg, cx, cy, outerRadius, innerRadius) {
    const signs = [
        { num: 1, symbol: '♈', name: 'Aries', startDeg: 0 },
        { num: 2, symbol: '♉', name: 'Taurus', startDeg: 30 },
        { num: 3, symbol: '♊', name: 'Gemini', startDeg: 60 },
        { num: 4, symbol: '♋', name: 'Cancer', startDeg: 90 },
        { num: 5, symbol: '♌', name: 'Leo', startDeg: 120 },
        { num: 6, symbol: '♍', name: 'Virgo', startDeg: 150 },
        { num: 7, symbol: '♎', name: 'Libra', startDeg: 180 },
        { num: 8, symbol: '♏', name: 'Scorpio', startDeg: 210 },
        { num: 9, symbol: '♐', name: 'Sagittarius', startDeg: 240 },
        { num: 10, symbol: '♑', name: 'Capricorn', startDeg: 270 },
        { num: 11, symbol: '♒', name: 'Aquarius', startDeg: 300 },
        { num: 12, symbol: '♓', name: 'Pisces', startDeg: 330 }
    ];

    signs.forEach(sign => {
        // Draw colored arc voor elk teken
        const startAngle = sign.startDeg * Math.PI / 180;
        const endAngle = (sign.startDeg + 30) * Math.PI / 180;

        const path = describeArc(cx, cy, outerRadius, innerRadius, startAngle, endAngle);

        const arc = createSVGElement('path', {
            d: path,
            fill: getSignColor(sign.num),
            stroke: '#999',
            'stroke-width': 1
        });
        svg.appendChild(arc);

        // Teken zodiac symbool in center van arc
        const midAngle = (sign.startDeg + 15) * Math.PI / 180;
        const textRadius = (outerRadius + innerRadius) / 2;
        const textX = cx + textRadius * Math.cos(midAngle - Math.PI / 2);
        const textY = cy + textRadius * Math.sin(midAngle - Math.PI / 2);

        const text = createSVGElement('text', {
            x: textX,
            y: textY,
            'text-anchor': 'middle',
            'dominant-baseline': 'middle',
            'font-size': 24,
            'font-weight': 'bold',
            fill: '#333'
        });
        text.textContent = sign.symbol;
        svg.appendChild(text);
    });
}

/**
 * STAP 1: Detect and draw INTERCEPTED SIGNS (signs not on any cusp)
 * - Detect which zodiac signs are missing from the 12 house cusps
 * - Draw light orange wedge in middle 50% of the house segment
 * - Place zodiac symbol in center of wedge
 */
function drawInterceptedSigns(svg, houses, cx, cy, outerRadius, innerRadius) {
    if (!houses || houses.length === 0) return;

    // Map zodiac symbols to sign numbers (1-12)
    const symbolToNumber = {
        '♈': 1, '♉': 2, '♊': 3, '♋': 4, '♌': 5, '♍': 6,
        '♎': 7, '♏': 8, '♐': 9, '♑': 10, '♒': 11, '♓': 12
    };

    const numberToSymbol = Object.fromEntries(
        Object.entries(symbolToNumber).map(([k, v]) => [v, k])
    );

    const numberToFile = {
        1: 'Aries.svg', 2: 'Taurus.svg', 3: 'Gemini.svg', 4: 'Cancer.svg',
        5: 'Leo.svg', 6: 'Virgo.svg', 7: 'Libra.svg', 8: 'Scorpio.svg',
        9: 'Sagittarius.svg', 10: 'Capricorn.svg', 11: 'Aquarius.svg', 12: 'Pisces.svg'
    };

    // ✅ Detect which signs are MISSING (= intercepted)
    const usedSigns = new Set();
    console.log('=== INTERCEPTED SIGNS DETECTION START ===');
    houses.forEach(house => {
        const signNum = symbolToNumber[house.signSymbol];
        if (signNum) {
            usedSigns.add(signNum);
            console.log(`House ${house.houseNumber}: ${house.signSymbol} = sign ${signNum}`);
        }
    });

    console.log('Used signs (sorted):', Array.from(usedSigns).sort((a,b) => a-b));
    console.log('All possible signs:', [1,2,3,4,5,6,7,8,9,10,11,12]);

    const interceptedSigns = [];
    for (let i = 1; i <= 12; i++) {
        if (!usedSigns.has(i)) {
            interceptedSigns.push(i);
            console.log(`❌ Sign ${i} (${numberToSymbol[i]}) is MISSING = intercepted!`);
        }
    }

    console.log('🔍 INTERCEPTED SIGNS:', interceptedSigns.map(n => `${numberToSymbol[n]} (${n})`));
    console.log('=== DETECTION END ===\n');

    // ✅ STORE INTERCEPTED SIGNS GLOBALLY for planet positioning
    window.interceptedSigns = interceptedSigns;
    window.symbolToNumber = symbolToNumber;

    if (interceptedSigns.length === 0) {
        console.log('✅ No intercepted signs in this chart');
        return;
    }

    // ✅ For each intercepted sign, find which house segment it falls in
    interceptedSigns.forEach(signNum => {
        console.log(`🔍 Looking for house segment for ${numberToSymbol[signNum]} (${signNum})...`);

        // Find the house segment where this sign should appear
        // Simple approach: check each consecutive pair of cusps
        let foundSegment = false;

        for (let i = 0; i < houses.length; i++) {
            const currentHouse = houses[i];
            const nextHouse = houses[(i + 1) % houses.length];

            const currentSignNum = symbolToNumber[currentHouse.signSymbol];
            const nextSignNum = symbolToNumber[nextHouse.signSymbol];

            console.log(`  Checking segment: House ${currentHouse.houseNumber} (${currentHouse.signSymbol}=${currentSignNum}) → House ${nextHouse.houseNumber} (${nextHouse.signSymbol}=${nextSignNum})`);

            // Check if intercepted sign is "between" these two signs
            // Two cases:
            // 1. Normal: current < next (e.g., Taurus=2 → Cancer=4, Gemini=3 is between)
            // 2. Wraparound: current > next (e.g., Pisces=12 → Taurus=2, Aries=1 is between)

            let isBetween = false;

            if (currentSignNum < nextSignNum) {
                // Normal case: sequential increase
                const distance = nextSignNum - currentSignNum;
                if (distance > 1) {
                    // Gap exists! Check if signNum fills it
                    isBetween = (signNum > currentSignNum && signNum < nextSignNum);
                }
            } else if (currentSignNum > nextSignNum) {
                // Wraparound case (e.g., Aquarius=11 → Aries=1, gap could be Pisces=12)
                // Or (Pisces=12 → Taurus=2, gap could be Aries=1)
                isBetween = (signNum > currentSignNum || signNum < nextSignNum);
            }

            if (isBetween) {
                console.log(`  ✅ FOUND! ${numberToSymbol[signNum]} is intercepted in House ${currentHouse.houseNumber}`);

                // ✅ Draw wedge for this intercepted sign in middle 50% of THIS house segment
                const startAngle = (currentHouse.houseNumber - 1) * 30;  // Astro angle
                const endAngle = startAngle + 30;

                // Middle 50%: from 25% to 75% of the 30° segment
                const wedgeStartAngle = startAngle + 7.5;  // 25% of 30°
                const wedgeEndAngle = endAngle - 7.5;      // 75% of 30°

                console.log(`  Drawing wedge: ${wedgeStartAngle}° to ${wedgeEndAngle}°`);

                drawInterceptedWedge(svg, cx, cy, outerRadius, innerRadius, 
                                    wedgeStartAngle, wedgeEndAngle, signNum, numberToSymbol, numberToFile);
                foundSegment = true;
                break;
            }
        }

        if (!foundSegment) {
            console.warn(`  ⚠️ Could not find house segment for ${numberToSymbol[signNum]}`);
        }
    });
}

/**
 * Draw a single intercepted sign wedge (light orange, middle 50% of segment)
 */
function drawInterceptedWedge(svg, cx, cy, outerRadius, innerRadius, startAngleDeg, endAngleDeg, signNum, numberToSymbol, numberToFile) {
    console.log(`🎨 Drawing wedge for ${numberToSymbol[signNum]}: astro ${startAngleDeg}° to ${endAngleDeg}°`);

    // Convert astro angles to SVG angles (180 - astroAngle)
    const svgStart = 180 - startAngleDeg;
    const svgEnd = 180 - endAngleDeg;

    // Convert to radians
    const startRad = svgStart * Math.PI / 180;
    const endRad = svgEnd * Math.PI / 180;

    // Calculate 4 corner points (EXACT like zodiac ring!)
    const x1_outer = cx + outerRadius * Math.cos(startRad);
    const y1_outer = cy + outerRadius * Math.sin(startRad);
    const x2_outer = cx + outerRadius * Math.cos(endRad);
    const y2_outer = cy + outerRadius * Math.sin(endRad);
    const x2_inner = cx + innerRadius * Math.cos(endRad);
    const y2_inner = cy + innerRadius * Math.sin(endRad);
    const x1_inner = cx + innerRadius * Math.cos(startRad);
    const y1_inner = cy + innerRadius * Math.sin(startRad);

    // Build wedge path (EXACT like zodiac ring segments!)
    const path = [
        'M', x1_outer, y1_outer,
        'A', outerRadius, outerRadius, 0, 0, 0, x2_outer, y2_outer, // Outer arc (counter-clockwise)
        'L', x2_inner, y2_inner, // Line to inner
        'A', innerRadius, innerRadius, 0, 0, 1, x1_inner, y1_inner, // Inner arc (clockwise)
        'Z'
    ].join(' ');

    const wedge = createSVGElement('path', {
        d: path,
        fill: 'rgba(255, 165, 0, 0.35)',
        stroke: 'rgba(255, 140, 0, 0.6)',
        'stroke-width': 2
    });
    svg.appendChild(wedge);

    // ✅ Place zodiac symbol in OUTER RING (not middle of wedge!)
    // Use zodiacInner (340) for icon placement, NOT the wedge innerRadius (55)
    const iconPlacementRadius = 360; // Between outer (380) and zodiacInner (340)

    const interceptMidAngle = (startAngleDeg + endAngleDeg) / 2;
    const interceptSvgMidAngle = 180 - interceptMidAngle;
    const interceptSvgMidRad = interceptSvgMidAngle * Math.PI / 180;

    const interceptIconX = cx + iconPlacementRadius * Math.cos(interceptSvgMidRad);
    const interceptIconY = cy + iconPlacementRadius * Math.sin(interceptSvgMidRad);

    // Use SVG image like other zodiac signs
    const interceptIconSize = 28;
    const interceptSvgFile = numberToFile[signNum];

    const interceptImage = createSVGElement('image', {
        href: `/images/AstrologicalSymbols/Astrological%20Symbols/SVG/${interceptSvgFile}`,
        x: interceptIconX - interceptIconSize / 2,
        y: interceptIconY - interceptIconSize / 2,
        width: interceptIconSize,
        height: interceptIconSize,
        opacity: 0.8
    });
    svg.appendChild(interceptImage);

    console.log(`✅ Drew intercepted ${numberToSymbol[signNum]} wedge from ${startAngleDeg}° to ${endAngleDeg}°`);

    // ✅ Place zodiac symbol in center of wedge
    const midAngleDeg = (startAngleDeg + endAngleDeg) / 2;
    const svgMidAngleDeg = 180 - midAngleDeg;
    const svgMidAngleRad = svgMidAngleDeg * Math.PI / 180;

    const midRadius = (outerRadius + innerRadius) / 2;
    const iconX = cx + midRadius * Math.cos(svgMidAngleRad);
    const iconY = cy + midRadius * Math.sin(svgMidAngleRad);

    // Use SVG image like other zodiac signs
    const iconSize = 28;  // Slightly smaller for intercepted
    const svgFile = numberToFile[signNum];

    const image = createSVGElement('image', {
        href: `/images/AstrologicalSymbols/Astrological%20Symbols/SVG/${svgFile}`,
        x: iconX - iconSize / 2,
        y: iconY - iconSize / 2,
        width: iconSize,
        height: iconSize,
        opacity: 0.8  // Slightly transparent to show it's intercepted
    });
    svg.appendChild(image);

    console.log(`Drew intercepted sign ${numberToSymbol[signNum]} in segment ${startAngleDeg}-${endAngleDeg}°`);
}

/**
 * STAP 1: Draw zodiac signs ON the cusp lines using INDIVIDUAL ETSY SVG FILES (drawn AFTER cusps)
 * Uses <image> elements pointing to actual SVG files - THIS WORKS in dynamic SVG!
 */
function drawZodiacSignsOnCusps(svg, houses, cx, cy, outerRadius, innerRadius) {
    if (!houses || houses.length === 0) return;

    // Map zodiac symbols to EXACT Etsy SVG filenames
    const symbolToFile = {
        '♈': 'Aries.svg',
        '♉': 'Taurus.svg',
        '♊': 'Gemini.svg',
        '♋': 'Cancer.svg',
        '♌': 'Leo.svg',
        '♍': 'Virgo.svg',
        '♎': 'Libra.svg',
        '♏': 'Scorpio.svg',
        '♐': 'Sagittarius.svg',
        '♑': 'Capricorn.svg',
        '♒': 'Aquarius.svg',
        '♓': 'Pisces.svg'
    };

    houses.forEach(house => {
        const astroAngle = (house.houseNumber - 1) * 30;
        const svgAngleDeg = 180 - astroAngle;
        const svgAngleRad = svgAngleDeg * Math.PI / 180;

        const textRadius = (outerRadius + innerRadius) / 2;
        const textX = cx + textRadius * Math.cos(svgAngleRad);
        const textY = cy + textRadius * Math.sin(svgAngleRad);

        // ✅ Transparent SVG icon directly on cusp line (no background!)
        const svgFile = symbolToFile[house.signSymbol] || 'Aries.svg';
        const iconSize = 32;

        const image = createSVGElement('image', {
            href: `/images/AstrologicalSymbols/Astrological%20Symbols/SVG/${svgFile}`,
            x: textX - iconSize / 2,
            y: textY - iconSize / 2,
            width: iconSize,
            height: iconSize
        });
        svg.appendChild(image);

        console.log(`Zodiac sign ${house.houseNumber}: ${house.signSymbol} (${svgFile}) @ ${astroAngle}° ON cusp`);
    });
}

/**
 * STAP 1: Draw centrale cirkel met huisnummers
 */
function drawCentralCircleWithHouseNumbers(svg, houses, cx, cy, centralRadius) {
    if (!houses || houses.length === 0) return;

    // ✅ Centrale cirkel
    const centralCircle = createSVGElement('circle', {
        cx: cx,
        cy: cy,
        r: centralRadius,
        fill: '#fefef8',
        stroke: '#333',
        'stroke-width': 1
    });
    svg.appendChild(centralCircle);

    // ✅ Huisnummers rond de centrale cirkel
    houses.forEach(house => {
        const astroAngle = (house.houseNumber - 1) * 30;
        const svgAngleDeg = 180 - astroAngle;
        const svgAngleRad = svgAngleDeg * Math.PI / 180;

        // Positioneer nummers net buiten de centrale cirkel
        const labelRadius = centralRadius + 15;
        const labelX = cx + labelRadius * Math.cos(svgAngleRad);
        const labelY = cy + labelRadius * Math.sin(svgAngleRad);

        const isMainAxis = (house.houseNumber === 1 || house.houseNumber === 4 ||
                            house.houseNumber === 7 || house.houseNumber === 10);

        // ✅ Voor main axes: toon NAAM ipv nummer
        const axisNames = { 1: 'ASC', 4: 'IC', 7: 'DESC', 10: 'MC' };
        const displayText = isMainAxis ? axisNames[house.houseNumber] : house.houseNumber.toString();

        // ✅ Witte achtergrond rechthoek
        const bgWidth = isMainAxis ? 35 : 20;
        const bgHeight = 16;

        const bgRect = createSVGElement('rect', {
            x: labelX - bgWidth / 2,
            y: labelY - bgHeight / 2,
            width: bgWidth,
            height: bgHeight,
            fill: '#ffffff',
            stroke: 'none'
        });
        svg.appendChild(bgRect);

        // Text (naam voor main axes, nummer voor andere)
        const label = createSVGElement('text', {
            x: labelX,
            y: labelY,
            'text-anchor': 'middle',
            'dominant-baseline': 'middle',
            'font-size': isMainAxis ? 12 : 14,
            'font-weight': isMainAxis ? 'bold' : 'normal',
            fill: '#333'
        });
        label.textContent = displayText;
        svg.appendChild(label);
    });
}

/**
 * STAP 1: Draw house cusps - SIMPEL: 12 lijnen @ 30° elk, TEGEN DE KLOK
 */
function drawHouseCusps(svg, houses, cx, cy, radius) {
    if (!houses || houses.length === 0) {
        console.warn('No house data provided!');
        return;
    }

    // Get ASC for reference
    const house1 = houses.find(h => h.houseNumber === 1);
    if (!house1) return;
    const ascLongitude = calculateCuspLongitude(house1.signSymbol, house1.coordinateString);

    houses.forEach(house => {
        // ✅ ECHTE longitude uit database
        const cuspLongitude = calculateCuspLongitude(house.signSymbol, house.coordinateString);

        // ✅ Verschil vanaf ASC
        const verschil = cuspLongitude - ascLongitude;
        const svgAngleDeg = 180 - verschil;  // ASC @ 180° (left)
        const svgAngleRad = svgAngleDeg * Math.PI / 180;

        const x2 = cx + radius * Math.cos(svgAngleRad);
        const y2 = cy + radius * Math.sin(svgAngleRad);

        const isMainAxis = (house.houseNumber === 1 || house.houseNumber === 4 ||
                            house.houseNumber === 7 || house.houseNumber === 10);

        const line = createSVGElement('line', {
            x1: cx,
            y1: cy,
            x2: x2,
            y2: y2,
            stroke: isMainAxis ? '#000' : '#666',
            'stroke-width': isMainAxis ? 1.5 : 1
        });
        svg.appendChild(line);
    });
}

/**
 * STAP 1: Toon cusp waarden DIRECT uit database - GEEN berekeningen!
 */
/**
 * STAP 1: Draw cusp values OUTSIDE outer circle (radial positioning)
 * - NO sign symbol (already shown at cusp line)
 * - Positioned OUTSIDE outer circle, extending to max zodiac inner circle
 * - LOWER than zodiac sign to avoid overlap
 * - Transparent (no background) - text overlay on circles
 */
function drawCuspValues(svg, houses, cx, cy, outerRadius, zodiacInner) {
    if (!houses || houses.length === 0) return;

    houses.forEach(house => {
        const astroAngle = (house.houseNumber - 1) * 30;
        const svgAngleDeg = 180 - astroAngle;
        const svgAngleRad = svgAngleDeg * Math.PI / 180;

        // ✅ ONLY coordinates (NO sign symbol!)
        const cuspText = house.coordinateString;

        console.log(`House ${house.houseNumber} cusp: ${cuspText}`);

        // ✅ For main axes (1,4,7,10), position MUCH further out to avoid zodiac icon overlap!
        const isMainAxis = (house.houseNumber === 1 || house.houseNumber === 4 ||
                            house.houseNumber === 7 || house.houseNumber === 10);

        // Special handling for MC (10, top) and IC (4, bottom)
        const isMC = house.houseNumber === 10;
        const isIC = house.houseNumber === 4;

        let textX, textY;

        if (isMC) {
            // MC: FIXED position - centered horizontally, just ABOVE outer circle
            textX = cx;
            textY = cy - outerRadius - 25;  // Just above outer circle
        } else if (isIC) {
            // IC: FIXED position - centered horizontally, just BELOW outer circle
            textX = cx;
            textY = cy + outerRadius + 25;  // Just below outer circle
        } else {
            // ASC/DESC and other cusps: radial positioning
            const textRadius = isMainAxis ? outerRadius + 50 : outerRadius + 30;
            textX = cx + textRadius * Math.cos(svgAngleRad);
            textY = cy + textRadius * Math.sin(svgAngleRad);

            if (!isMainAxis) {
                textY += 5;   // Normal cusps: slight downward offset
            }
        }

        // ✅ NO background - transparent BOLD text over circles!
        const text = createSVGElement('text', {
            x: textX,
            y: textY,
            'text-anchor': 'middle',
            'dominant-baseline': 'middle',
            'font-size': isMainAxis ? 12 : 11, // Slightly larger for main axes
            'font-weight': 'bold',
            fill: '#000'
        });
        text.textContent = cuspText;
        svg.appendChild(text);
    });
}

/**
 * STAP 1: Draw ASC/MC/DESC/IC labels op vaste posities
 */
function drawAxisLabels(svg, houses, cx, cy, radius) {
    if (!houses || houses.length === 0) return;

    const axes = [
        { houseNum: 1, label: 'ASC', astroAngle: 0 },
        { houseNum: 4, label: 'IC', astroAngle: 90 },
        { houseNum: 7, label: 'DESC', astroAngle: 180 },
        { houseNum: 10, label: 'MC', astroAngle: 270 }
    ];

    axes.forEach(axis => {
        const svgAngleDeg = 180 - axis.astroAngle;
        const svgAngleRad = svgAngleDeg * Math.PI / 180;

        const labelDistance = 40;
        const labelX = cx + (radius + labelDistance) * Math.cos(svgAngleRad);
        const labelY = cy + (radius + labelDistance) * Math.sin(svgAngleRad);

        const text = createSVGElement('text', {
            x: labelX,
            y: labelY,
            'text-anchor': 'middle',
            'dominant-baseline': 'middle',
            'font-size': 16,
            'font-weight': 'bold',
            fill: '#000'
        });
        text.textContent = axis.label;
        svg.appendChild(text);
    });
}

// ============================================================================
// STAP 2: PLANET PLACEMENT WITH DYNAMIC SPACING
// ============================================================================

/**
 * STAP 2: Draw planets with adaptive sizing based on max concentration
 */
function drawPlanets(svg, planets, houses, cx, cy, outerPlanetRadius, innerPlanetRadius) {
    console.log('=== DRAWING PLANETS START ===');
    console.log(`Total planets to draw: ${planets.length}`);
    console.log('Planet data:', planets);

    // STAP 2A: Pre-analyse - bereken max planeten per huis
    const maxPlanetsPerHouse = calculateMaxPlanetsOnOneSide(planets, houses);
    console.log(`Max planets in any house: ${maxPlanetsPerHouse}`);

    // STAP 2B: Bereken dynamische schaling
    const availableSpace = outerPlanetRadius - innerPlanetRadius; // 280 - 180 = 100px
    const spacing = maxPlanetsPerHouse > 1 ? availableSpace / maxPlanetsPerHouse : 20;
    const iconSize = Math.max(Math.min(spacing * 0.7, 24), 12); // min 12px, max 24px

    console.log(`Dynamic spacing: ${spacing}px, icon size: ${iconSize}px`);

    // STAP 2C: Groepeer planeten per huis
    const planetsByHouse = groupPlanetsByHouseAndSide(planets, houses);
    console.log(`Planet groups: ${planetsByHouse.length}`);

    // STAP 2D: Plaats elke planeet
    planetsByHouse.forEach(group => {
        console.log(`Drawing group for house ${group.house}: ${group.planets.length} planets`);

        group.planets.forEach((planet, index) => {
            // Bereken radius: eerste planeet op innerPlanetRadius, dan steeds verder naar buiten
            const radius = innerPlanetRadius + (index * spacing) + (spacing / 2);

            console.log(`  Planet ${planet.symbol} (house ${planet.houseNumber}): index=${index}, radius=${radius}`);

            drawPlanet(svg, planet, cx, cy, radius, iconSize);
        });
    });

    console.log('=== DRAWING PLANETS END ===');
}

/**
 * Calculate max number of planets in any house (for dynamic spacing)
 */
function calculateMaxPlanetsOnOneSide(planets, houses) {
    let maxCount = 0;

    // Count planets per house
    for (let houseNum = 1; houseNum <= 12; houseNum++) {
        const count = planets.filter(p => p.houseNumber === houseNum).length;
        if (count > maxCount) {
            maxCount = count;
            console.log(`House ${houseNum}: ${count} planets (new max)`);
        }
    }

    return maxCount;
}

/**
 * Group planets by SIGN (not house!), so they stack radially on the same cusp line
 */
function groupPlanetsByHouseAndSide(planets, houses) {
    const groups = [];

    // Group planets by their ACTUAL house number (from database)
    const houseNumbers = [...new Set(planets.map(p => p.houseNumber))];

    houseNumbers.forEach(houseNum => {
        const planetsInHouse = planets.filter(p => p.houseNumber === houseNum);

        if (planetsInHouse.length === 0) return;

        // Sort by longitude ascending (so they stack in order)
        planetsInHouse.sort((a, b) => parseFloat(a.longitude) - parseFloat(b.longitude));

        // Find the house data for this house number
        const houseData = houses.find(h => h.houseNumber === houseNum);

        if (!houseData) {
            console.warn(`No house data found for house ${houseNum}`);
            return;
        }

        console.log(`House ${houseNum} (cusp ${houseData.signSymbol}): ${planetsInHouse.length} planets:`, planetsInHouse.map(p => `${p.symbol}@${parseFloat(p.longitude).toFixed(1)}°`));

        groups.push({ house: houseNum, sign: houseData.signSymbol, planets: planetsInHouse });
    });

    return groups;
}

/**
 * Check if planet is in an intercepted sign
 */
function isPlanetIntercepted(planetLongitude, planetSignSymbol) {
    if (!window.interceptedSigns || !window.symbolToNumber) return false;

    const signNum = window.symbolToNumber[planetSignSymbol];
    return window.interceptedSigns.includes(signNum);
}

/**
 * Draw planet RELATIVE TO ASC (always at LEFT)
 * ASC = 180° SVG (9 o'clock), count CCW from there
 */
function drawPlanet(svg, planet, cx, cy, baseRadius, iconSize) {
    const planetLongitude = parseFloat(planet.longitude);

    // Get ASC longitude
    const house1 = window.chartData.houses.find(h => h.houseNumber === 1);
    if (!house1) {
        console.error('ASC (house 1) not found!');
        return;
    }
    const ascLongitude = calculateCuspLongitude(house1.signSymbol, house1.coordinateString);

    // ✅ VERSCHIL vanaf ASC, tel linksom
    const verschil = planetLongitude - ascLongitude;
    const svgAngleDeg = 180 - verschil;  // ASC @ 180°, linksom
    const svgAngleRad = svgAngleDeg * Math.PI / 180;

    // ✅ CHECK IF INTERCEPTED
    const isIntercepted = isPlanetIntercepted(planetLongitude, planet.signSymbol);

    let radius = baseRadius;

    if (isIntercepted) {
        // ✅ INTERCEPTED: Radial positioning (high→outer, low→inner)
        const degreesInSign = planetLongitude % 30;
        const radiusFactor = degreesInSign / 30;
        const minRadius = 180;
        const maxRadius = 280;
        radius = minRadius + (radiusFactor * (maxRadius - minRadius));

        console.log(`🔶 ${planet.symbol}: INTERCEPTED @ ${degreesInSign.toFixed(1)}° in sign, ${verschil.toFixed(1)}° from ASC`);
    } else {
        console.log(`${planet.symbol}: ${verschil.toFixed(1)}° from ASC (house ${planet.houseNumber})`);
    }

    const x = cx + radius * Math.cos(svgAngleRad);
    const y = cy + radius * Math.sin(svgAngleRad);

    // Map planet symbol to SVG filename (with correct naming convention)
    const planetFiles = {
        '☉': '01_P_Sun.svg',
        '☽': '02_P_Moon.svg',
        '☿': '03_P_Mercury.svg',
        '♀': '04_P_Venus.svg',
        '♂': '05_P_Mars.svg',
        '♃': '06_P_Jupiter.svg',
        '♄': '07_P_Saturn.svg',
        '♅': '08_P_Uranus.svg',
        '♆': '09_P_Neptune.svg',
        '♇': '10_P_Pluto.svg',
        '☊': '11_P_Ascending Node.svg',
        '⚸': '12_P_Chiron.svg',
        '⊕': '13_P_ParsFortuna.svg',  // ✅ FIXED: ⊕ (circled plus) not ⊗!
        '☋': '21_P_Descending Node.svg'
    };

    const svgFile = planetFiles[planet.symbol] || '01_P_Sun.svg';

    // Draw planet icon (using correct SVG path)
    const planetImage = createSVGElement('image', {
        href: `/IMAGE/HOROSCOPE/PLANETS/SVG/${svgFile}`,
        x: x - iconSize / 2,
        y: y - iconSize / 2,
        width: iconSize,
        height: iconSize
    });
    svg.appendChild(planetImage);

    // Calculate position for text
    const textRadius = radius - iconSize - 3;
    const textX = cx + textRadius * Math.cos(svgAngleRad);
    const textY = cy + textRadius * Math.sin(svgAngleRad);

    // Format as degrees/minutes/seconds within sign
    const planetDegreesInSign = planetLongitude % 30;
    const deg = Math.floor(planetDegreesInSign);
    const minDecimal = (planetDegreesInSign % 1) * 60;
    const min = Math.floor(minDecimal);
    const sec = Math.floor((minDecimal % 1) * 60);
    const coordinateText = `${deg}° ${min}' ${sec}"`;

    // Draw coordinate text
    const text = createSVGElement('text', {
        x: textX,
        y: textY,
        'text-anchor': 'middle',
        'dominant-baseline': 'middle',
        'font-size': 8,
        'font-weight': 'bold',
        fill: '#000'
    });
    text.textContent = coordinateText;
    svg.appendChild(text);

    // Draw retrograde indicator
    if (planet.direction === 'R') {
        const retroText = createSVGElement('text', {
            x: x + iconSize / 2 + 2,
            y: y - iconSize / 2,
            'font-size': 8,
            'font-weight': 'bold',
            fill: '#ff0000'
        });
        retroText.textContent = 'R';
        svg.appendChild(retroText);
    }
}

/**
 * Parse coordinate string to decimal degrees
 * Example: "22° 32' 51"" → 22.547°
 */
function parseCoordinateString(coordStr) {
    const match = coordStr.match(/(\d+)°\s*(\d+)'\s*(\d+)"/);
    if (!match) {
        console.error('Could not parse coordinate string:', coordStr);
        return 0;
    }

    const deg = parseInt(match[1]);
    const min = parseInt(match[2]);
    const sec = parseInt(match[3]);

    return deg + (min / 60) + (sec / 3600);
}

// ============================================================================
// HELPER FUNCTIONS
// ============================================================================

/**
 * Calculate absolute longitude (0-360°) from sign symbol + coordinate string
 * Example: ♌ (Leo = 120°) + "05° 38' 44"" = 125.646°
 */
function calculateCuspLongitude(signSymbol, coordinateString) {
    // Map sign symbols to base degrees (sign start)
    const signBases = {
        '♈': 0,    // Aries
        '♉': 30,   // Taurus
        '♊': 60,   // Gemini
        '♋': 90,   // Cancer
        '♌': 120,  // Leo
        '♍': 150,  // Virgo
        '♎': 180,  // Libra
        '♏': 210,  // Scorpio
        '♐': 240,  // Sagittarius
        '♑': 270,  // Capricorn
        '♒': 300,  // Aquarius
        '♓': 330   // Pisces
    };

    const signBase = signBases[signSymbol] || 0;

    // Parse coordinate string: " 05° 38' 44""
    const match = coordinateString.match(/(\d+)°\s*(\d+)'\s*(\d+)"/);
    if (!match) {
        console.error('Could not parse coordinate string:', coordinateString);
        return signBase;
    }

    const deg = parseInt(match[1]);
    const min = parseInt(match[2]);
    const sec = parseInt(match[3]);

    const withinSignDegrees = deg + (min / 60) + (sec / 3600);
    const absoluteLongitude = signBase + withinSignDegrees;

    return absoluteLongitude;
}

/**
 * Get zodiac sign symbol by number
 */
function getSignSymbolByNumber(signNum) {
    const symbols = {
        1: '♈',  // Aries
        2: '♉',  // Taurus
        3: '♊',  // Gemini
        4: '♋',  // Cancer
        5: '♌',  // Leo
        6: '♍',  // Virgo
        7: '♎',  // Libra
        8: '♏',  // Scorpio
        9: '♐',  // Sagittarius
        10: '♑', // Capricorn
        11: '♒', // Aquarius
        12: '♓'  // Pisces
    };
    return symbols[signNum] || '';
}

/**
 * Get element color for zodiac sign symbol
 */
function getElementColorForSign(signSymbol) {
    const elementColors = {
        '♈': '#ffe0e0',  // Aries - Fire
        '♉': '#e0ffe0',  // Taurus - Earth
        '♊': '#ffffcc',  // Gemini - Air
        '♋': '#e0e0ff',  // Cancer - Water
        '♌': '#ffe0e0',  // Leo - Fire
        '♍': '#e0ffe0',  // Virgo - Earth
        '♎': '#ffffcc',  // Libra - Air
        '♏': '#e0e0ff',  // Scorpio - Water
        '♐': '#ffe0e0',  // Sagittarius - Fire
        '♑': '#e0ffe0',  // Capricorn - Earth
        '♒': '#ffffcc',  // Aquarius - Air
        '♓': '#e0e0ff'   // Pisces - Water
    };
    return elementColors[signSymbol] || '#f5f5f0';
}

/**
 * Create SVG element with attributes
 */
function createSVGElement(tag, attrs) {
    const elem = document.createElementNS('http://www.w3.org/2000/svg', tag);
    for (let key in attrs) {
        elem.setAttribute(key, attrs[key]);
    }
    return elem;
}

/**
 * Describe arc path for SVG (for zodiac ring segments)
 */
function describeArc(cx, cy, outerRadius, innerRadius, startAngle, endAngle) {
    const x1 = cx + outerRadius * Math.cos(startAngle);
    const y1 = cy + outerRadius * Math.sin(startAngle);
    const x2 = cx + outerRadius * Math.cos(endAngle);
    const y2 = cy + outerRadius * Math.sin(endAngle);
    const x3 = cx + innerRadius * Math.cos(endAngle);
    const y3 = cy + innerRadius * Math.sin(endAngle);
    const x4 = cx + innerRadius * Math.cos(startAngle);
    const y4 = cy + innerRadius * Math.sin(startAngle);

    // Determine if arc should be large (>180°) or small
    const largeArcFlag = Math.abs(endAngle - startAngle) > Math.PI ? 1 : 0;

    return [
        'M', x1, y1,
        'A', outerRadius, outerRadius, 0, largeArcFlag, 1, x2, y2,
        'L', x3, y3,
        'A', innerRadius, innerRadius, 0, largeArcFlag, 0, x4, y4,
        'Z'
    ].join(' ');
}

/**
 * Describe arc path for SVG (voor zodiac ring colored arcs)
 */
function describeArc(cx, cy, outerRadius, innerRadius, startAngle, endAngle) {
    const x1 = cx + outerRadius * Math.cos(startAngle - Math.PI / 2);
    const y1 = cy + outerRadius * Math.sin(startAngle - Math.PI / 2);
    const x2 = cx + outerRadius * Math.cos(endAngle - Math.PI / 2);
    const y2 = cy + outerRadius * Math.sin(endAngle - Math.PI / 2);
    const x3 = cx + innerRadius * Math.cos(endAngle - Math.PI / 2);
    const y3 = cy + innerRadius * Math.sin(endAngle - Math.PI / 2);
    const x4 = cx + innerRadius * Math.cos(startAngle - Math.PI / 2);
    const y4 = cy + innerRadius * Math.sin(startAngle - Math.PI / 2);

    return [
        'M', x1, y1,
        'A', outerRadius, outerRadius, 0, 0, 1, x2, y2,
        'L', x3, y3,
        'A', innerRadius, innerRadius, 0, 0, 0, x4, y4,
        'Z'
    ].join(' ');
}

/**
 * Get color for zodiac sign (element colors)
 */
function getSignColor(signNum) {
    // Element colors: Fire=red, Earth=green, Air=yellow, Water=blue
    const colors = {
        1: '#ffe0e0',  // Aries - Fire
        2: '#e0ffe0',  // Taurus - Earth
        3: '#ffffcc',  // Gemini - Air
        4: '#e0e0ff',  // Cancer - Water
        5: '#ffe0e0',  // Leo - Fire
        6: '#e0ffe0',  // Virgo - Earth
        7: '#ffffcc',  // Libra - Air
        8: '#e0e0ff',  // Scorpio - Water
        9: '#ffe0e0',  // Sagittarius - Fire
        10: '#e0ffe0', // Capricorn - Earth
        11: '#ffffcc', // Aquarius - Air
        12: '#e0e0ff'  // Pisces - Water
    };
    return colors[signNum] || '#fff';
}
