-- SPDX-License-Identifier: GPL-3.0-only

on run
	set executablePath to (POSIX path of (path to home folder)) & "Applications/JPEGli.app/Contents/MacOS/JPEGli"
	try
		repeat
			set savedValues to paragraphs of (my presetCommand(executablePath, {"--preset-read"}))
			set useEnglish to item 1 of savedValues is "en"
			set settingKeys to {"formats", "jpegQuality", "webQuality", "lossless", "avifQuality", "avifDepth", "resize", "axis", "size", "direction", "gamma", "formatFolders", "sliderLimit", "gpuMode"}
			-- The script can be updated separately from JPEGli 1.4.
			if (count of savedValues) is 14 then set settingKeys to items 1 thru 13 of settingKeys
			set germanLabels to {"Ausgabeformate", "JPG-Qualität", "WebP-Qualität", "WebP verlustfrei", "AVIF-Qualität", "AVIF-Bittiefe", "Bildgröße ändern", "Zielkante", "Zielgröße (px)", "Skaliermodus", "Gammakorrektur", "Ordner je Format", "Schieber-Obergrenze (px)", "GPU-Beschleunigung"}
			set englishLabels to {"Output formats", "JPG quality", "WebP quality", "Lossless WebP", "AVIF quality", "AVIF bit depth", "Resize images", "Target edge", "Target size (px)", "Resize direction", "Gamma correction", "Folders by format", "Slider upper limit (px)", "GPU acceleration"}
			set fieldLabels to my localText(germanLabels, englishLabels, useEnglish)
			set menuItems to {}
			repeat with fieldIndex from 1 to count of settingKeys
				set savedNumber to (item (fieldIndex + 1) of savedValues) as integer
				set end of menuItems to (item fieldIndex of fieldLabels) & "  ·  " & (my currentLabel(fieldIndex, savedNumber, useEnglish))
			end repeat
			set openLabel to my localText("JPEGli öffnen …", "Open JPEGli …", useEnglish)
			set end of menuItems to openLabel
			set promptText to my localText("JPEGli-Exportvorgabe für Capture One. Wähle eine Einstellung zum Bearbeiten.", "JPEGli export preset for Capture One. Select a setting to edit.", useEnglish)
			set editLabel to my localText("Bearbeiten", "Edit", useEnglish)
			set closeLabel to my localText("Schließen", "Close", useEnglish)
			set selectionResult to choose from list menuItems with title "JPEGli" with prompt promptText OK button name editLabel cancel button name closeLabel
			if selectionResult is false then return
			set selectedLabel to item 1 of selectionResult
			if selectedLabel is openLabel then
				do shell script "/usr/bin/open -b local.c1jpegli.app"
				return
			end if
			set chosenIndex to my indexOf(selectedLabel, menuItems)
			try
				set savedNumber to (item (chosenIndex + 1) of savedValues) as integer
				set changedValue to my showEditor(chosenIndex, item chosenIndex of fieldLabels, savedNumber, useEnglish)
				if changedValue is not missing value then my presetCommand(executablePath, {"--preset-set", item chosenIndex of settingKeys, changedValue as text})
			on error problemText number problemNumber
				if problemNumber is not -128 then display alert problemText as warning
			end try
		end repeat
	on error problemText number problemNumber
		if problemNumber is not -128 then display alert "JPEGli" message problemText as warning
	end try
end run

on presetCommand(executablePath, commandArguments)
	set shellCommand to quoted form of executablePath
	repeat with commandArgument in commandArguments
		set shellCommand to shellCommand & " " & quoted form of (contents of commandArgument)
	end repeat
	return do shell script shellCommand
end presetCommand

on localText(germanValue, englishValue, useEnglish)
	if useEnglish then return englishValue
	return germanValue
end localText

on indexOf(needle, haystack)
	repeat with itemIndex from 1 to count of haystack
		if item itemIndex of haystack is needle then return itemIndex
	end repeat
	error "Unknown setting"
end indexOf

on activeFormats(formatMask)
	set activeList to {}
	set formatNames to {"JPG", "WebP", "AVIF"}
	set formatFlags to {1, 2, 4}
	repeat with formatIndex from 1 to 3
		if (formatMask div (item formatIndex of formatFlags)) mod 2 is 1 then set end of activeList to item formatIndex of formatNames
	end repeat
	return activeList
end activeFormats

on fieldOptions(fieldIndex, useEnglish)
	if fieldIndex is in {4, 7, 11, 12} then
		return {my localText({"Aus", "Ein"}, {"Off", "On"}, useEnglish), {0, 1}}
	else if fieldIndex is 6 then
		return {my localText({"8 Bit", "10 Bit"}, {"8-bit", "10-bit"}, useEnglish), {8, 10}}
	else if fieldIndex is 8 then
		return {my localText({"Breite", "Höhe", "Längste Kante", "Kürzeste Kante"}, {"Width", "Height", "Long edge", "Short edge"}, useEnglish), {0, 1, 2, 3}}
	else if fieldIndex is 10 then
		return {my localText({"Nur verkleinern", "Nur vergrößern", "In beide Richtungen"}, {"Reduce only", "Enlarge only", "In both directions"}, useEnglish), {0, 1, 2}}
	else if fieldIndex is 14 then
		return {my localText({"Automatisch", "GPU bevorzugen", "Nur CPU"}, {"Auto", "Prefer GPU", "CPU only"}, useEnglish), {0, 1, 2}}
	end if
	return {{}, {}}
end fieldOptions

on currentLabel(fieldIndex, savedNumber, useEnglish)
	if fieldIndex is 1 then
		set formatsText to ""
		repeat with formatName in (my activeFormats(savedNumber))
			if formatsText is not "" then set formatsText to formatsText & ", "
			set formatsText to formatsText & (contents of formatName)
		end repeat
		return formatsText
	end if
	set optionPair to my fieldOptions(fieldIndex, useEnglish)
	if item 1 of optionPair is {} then return savedNumber as text
	set currentIndex to my indexOf(savedNumber, item 2 of optionPair)
	return item currentIndex of (item 1 of optionPair)
end currentLabel

on showEditor(fieldIndex, fieldLabel, savedNumber, useEnglish)
	set saveLabel to my localText("Speichern", "Save", useEnglish)
	set cancelLabel to my localText("Abbrechen", "Cancel", useEnglish)
	if fieldIndex is 1 then
		set checkedFormats to my activeFormats(savedNumber)
		set pickedFormats to choose from list {"JPG", "WebP", "AVIF"} with title "JPEGli" with prompt fieldLabel default items checkedFormats OK button name saveLabel cancel button name cancelLabel with multiple selections allowed
		if pickedFormats is false then return missing value
		set formatMask to 0
		if "JPG" is in pickedFormats then set formatMask to formatMask + 1
		if "WebP" is in pickedFormats then set formatMask to formatMask + 2
		if "AVIF" is in pickedFormats then set formatMask to formatMask + 4
		return formatMask
	end if
	set optionPair to my fieldOptions(fieldIndex, useEnglish)
	set optionLabels to item 1 of optionPair
	if optionLabels is not {} then
		set currentOption to my currentLabel(fieldIndex, savedNumber, useEnglish)
		set promptText to fieldLabel
		if fieldIndex is 6 then set promptText to promptText & return & (my localText("8-Bit-Quellen bleiben bei 8 Bit.", "8-bit sources stay at 8 bits.", useEnglish))
		if fieldIndex is 14 then set promptText to promptText & return & (my localText("Automatisch nutzt Metal beim Skalieren, wenn es schneller ist. Die CPU übernimmt bei Bedarf und kodiert AVIF immer in 4:4:4.", "Auto uses Metal for faster resize steps. The CPU takes over when needed and always encodes AVIF in 4:4:4.", useEnglish))
		set pickedOption to choose from list optionLabels with title "JPEGli" with prompt promptText default items {currentOption} OK button name saveLabel cancel button name cancelLabel
		if pickedOption is false then return missing value
		set optionIndex to my indexOf(item 1 of pickedOption, optionLabels)
		return item optionIndex of (item 2 of optionPair)
	end if
	set allowedRange to "0–100"
	if fieldIndex is 2 then set allowedRange to "1–100"
	if fieldIndex is in {9, 13} then set allowedRange to "1–65535"
	set enteredNumber to display dialog (fieldLabel & " (" & allowedRange & ")") default answer (savedNumber as text) with title "JPEGli" buttons {cancelLabel, saveLabel} default button saveLabel cancel button cancelLabel
	return text returned of enteredNumber
end showEditor
