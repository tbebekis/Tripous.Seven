# Grid Navigation Spec

## Edit Mode
- Edit mode means the cell shows its inplace editor.
- When a text cell enters edit mode, the editor selects all text.
- Printable text, `Enter`, and `F2` put the current cell in edit mode.
- When a printable key opens edit mode, the typed character is not posted automatically. The editor opens with the existing value selected.

## Tab Navigation
- Standalone `GroupGrid` controls and bound detail grids follow the same rules.
- `Tab` moves to the next editable cell in display order. `Shift+Tab` moves to the previous editable cell. Both skip hidden and read-only columns.
- If the current cell is read-only, start the search at its actual position and move in the requested direction.
- From the last editable cell in a row, `Tab` continues at the first editable cell in the next visible data row.
- From the first editable cell in a row, `Shift+Tab` continues at the last editable cell in the previous visible data row.
- If an editor is open, either key first attempts to commit the cell value. After a successful commit, move to the next editable cell in the requested direction if one exists. Otherwise, follow the boundary rules below.

## Invalid numeric input
- If the numeric editor cannot convert the text to the column type, keep the editor focused on the same cell and show an error. Preserve both the draft text and the last stored value.
- This applies to malformed numbers, values outside the target type's range and blank text that the column cannot parse.
- While conversion fails, `Tab`, `Shift+Tab` and `Enter` stay in the editor, including at the grid boundaries. The grid does not post the draft.
- After correction, a successful commit clears the error and follows the usual navigation rules. `Escape` discards the draft, clears the error and displays the original value.

## Rejected cell edits
- Each attempt to leave an editor runs each applicable validation stage at most once. If `CellValidating` cancels, skip `CellValueCommitting`.
- If either stage cancels, keep the same cell and editor focused. Preserve the draft and the stored value. Mark the editor and show `ErrorMessage` when supplied.
- Consume `Tab`, `Shift+Tab` or `Enter` on rejection. A click on another cell or control in the same window must not move selection or activate the target. A focus transfer must also respect rejection.
- After correction, a successful retry clears the error and proceeds normally. `Escape` discards the draft and clears the error without another validation attempt.

## Arrow Navigation
- In edit mode, `Left` and `Right` are handled by the inplace editor.
- Outside edit mode, `Left` and `Right` move between cells in the current row.
- Outside edit mode, `Up` and `Down` move between rows and keep the current column.
- If the grid has focus but no current cell, arrow navigation first establishes a current cell.

## Enter
- Outside edit mode, `Enter` puts the current cell in edit mode.
- In edit mode, `Enter` attempts to commit the current editor value.
- After `Enter` commits, edit mode closes and the same cell remains selected.
- `Enter` does not move to the next cell or row.

## Escape
- In edit mode, `Escape` cancels the current cell edit.
- Cancel restores the old cell value.
- After cancel, edit mode closes and the same cell remains selected.

## Boundaries
- `Left` and `Right` stay within the current row. `Tab` and `Shift+Tab` can cross row boundaries as described above.
- With no editor open, `Tab` at the last editable cell of the entire grid moves focus to the next control in the form's tab order. `Shift+Tab` at the first editable cell moves focus to the previous control.
- With an editor open at either boundary, the first outward keypress commits a valid value, closes the editor and keeps focus on the same grid cell. Pressing the same key combination again moves focus out of the grid.
- Neither direction wraps to the opposite end of the grid.

## Responsibilities
- `GroupGridBinder` and `UiItemDetails` configure bound columns and detail editors.
- `GroupGrid` handles keyboard input and editor commits.
- `GroupGridEngine.MoveCurrentToNextEditableCell` selects the destination for `Tab` and `Shift+Tab`.
