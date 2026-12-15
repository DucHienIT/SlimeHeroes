// Serialized as int in assets: append only.
public enum TeleEffect { Stun, Sick, Burn }

// What a hex that stuns an item turns it into on screen (TeleDef.Look): the demo's stone, or a chapter's own coat
// (ice in Frostfang Caverns, mud in the Sunken Swamp, roots in Elderwood, dark blood in Castle Nocturne). Looks only: the
// rules are the stun's whatever the coat. Serialized as int in assets: append only.
public enum HexLook { Stone, Ice, Mud, Vine, Blood }
