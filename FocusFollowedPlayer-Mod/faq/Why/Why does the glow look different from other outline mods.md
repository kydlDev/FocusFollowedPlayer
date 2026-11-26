Why does the glow look different from other outline mods?

The outline is drawn with three copies of every visible part of the player and a stencil bit: one clears the bit around the player, one marks the player, one draws the outline only where the bit is not set. The clearing step keeps the outline visible even when other effects on screen use the same bit.
