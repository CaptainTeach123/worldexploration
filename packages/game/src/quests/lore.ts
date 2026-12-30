/**
 * Folklore. Each entry begins empty and gains lines from clues, and some accounts contradict each other.
 * `true` lines describe how the simulation really behaves. The game never says which are which.
 */
export interface LoreLine { text: string; source: string; reliable: boolean }
export interface LoreEntry { id: string; title: string; epithet: string; lines: LoreLine[] }

export const LORE: Record<string, LoreEntry> = {
  hound: { id: 'hound', title: 'The Hollow Hound', epithet: 'It walks where someone walks alone.', lines: [
    { text: 'It follows for miles before it closes. It keeps to the one who lags behind, and leaves a tight company be.', source: "Widow Aske's diary", reliable: true },
    { text: 'Fire in the hand will hold it off. Fire on the ground, better.', source: 'Last-Light Shrine', reliable: true },
    { text: 'Look away and it will lose interest.', source: 'Caravan ledger', reliable: false },
    { text: 'Iron passes through it like a bad dream. Silver does not.', source: 'Chapel record', reliable: true },
  ] },
  warden: { id: 'warden', title: 'The Wychwood Warden', epithet: 'Older than the road that offends it.', lines: [
    { text: 'It does not hunt. It answers. Fell nothing and burn nothing inside the Reproaches, and pass.', source: 'Carving on the ninth stone', reliable: true },
    { text: 'Set a rowan sprig down before it, as our mothers did, and stand still.', source: 'Carving on the ninth stone', reliable: true },
    { text: 'A great fire will drive it back to root.', source: 'Caravan ledger', reliable: false },
    { text: 'We made our camp inside the stones, for shelter. God forgive us, we cut the oak for kindling.', source: 'Caravan journal', reliable: true },
  ] },
  voice: { id: 'voice', title: 'The Borrowed Voice', epithet: 'It has heard you speak.', lines: [
    { text: 'My husband called from the trees on the third night. My husband is under the yew.', source: "Widow Aske's diary", reliable: true },
    { text: 'It leaves no track. What leaves no track cannot step over salt.', source: 'Toll stone at the Marrow', reliable: true },
    { text: 'Answer it, and it must answer truthfully.', source: 'Toll stone at the Marrow', reliable: false },
    { text: 'A struck bell is no one’s voice. It shrinks from the sound and for a moment you will see it.', source: 'Chapel record', reliable: true },
  ] },
};
/** What each clue teaches: [entry, line index]. */
export const CLUES: Record<string, { title: string; text: string; teaches: [string, number][] }> = {
  shrine_rule: { title: 'Last-Light Shrine', text: '“Beyond this lamp no ward holds. Carry fire. Go in company. Be under a roof, or be ready.”', teaches: [['hound', 1]] },
  aske_diary: { title: "Widow Aske's Diary", text: '“Third night. He calls me by the name only he used. The dog that is not a dog sits past the well and waits for me to go out alone.”', teaches: [['hound', 0], ['voice', 0]] },
  wagon_ledger: { title: 'Caravan Ledger', text: '“Axle gone. Master Corvin says press on, a large enough fire settles any quarrel with the wood. The dog again. Do not look at it, he says.”', teaches: [['hound', 2], ['warden', 2]] },
  bridge_stone: { title: 'Toll Stone', text: '“Pay the Marrow in salt. It pours a line the voiceless cannot cross.”', teaches: [['voice', 1], ['voice', 2]] },
  stones_carving: { title: 'The Ninth Stone', text: '“Here is the agreement. No blade to living wood. No flame within the ring. Rowan, laid down, says that you remember.”', teaches: [['warden', 0], ['warden', 1]] },
  chapel_record: { title: 'Chapel Record', text: '“Brother Emmerich rang the hand bell until dawn and it could not hold its shape near him. We buried the hound’s work in the north row. The silvered blade is gone with him.”', teaches: [['voice', 3], ['hound', 3]] },
  caravan_journal: { title: 'Master Corvin’s Journal', text: '“We cut the oak. It came at dusk with the stones still on its shoulders. Those who ran, ran toward the voices. I send the reliquary ahead to Saint Veyr’s with the boy. If you read this, do not follow us. Follow the road.”', teaches: [['warden', 3]] },
};
