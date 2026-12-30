import type { QuestState } from '@tln/shared/protocol';
import type { WorldMap } from '../world/worldMap';

/** Stages of the first expedition. A stage advances on a named trigger. */
export const EXPEDITION: { on: string; title: string; text: string; poi?: string; reward?: number }[] = [
  { on: 'talk:warden_captain', title: 'The Missing Caravan', text: 'Speak with Captain Ysolde outside the Guild of Wardens, on the east side of the square.' },
  { on: 'leave:gravehaven', title: 'Prepare', text: 'Abbey Road is longer than any day. Buy firewood, oil and whatever you believe in, then leave by the north gate.', reward: 40 },
  { on: 'clue:wagon_ledger', title: 'The Abbey Road', text: 'Follow the road north and look for signs of Master Corvin’s caravan. Be ready to camp before sunset.', poi: 'wagon' },
  { on: 'clue:caravan_journal', title: 'Past the Marrow', text: 'One wagon was abandoned. The rest crossed the toll bridge and went deeper into the Wychwood.', poi: 'caravan' },
  { on: 'reach:abbey', title: 'Follow the Road', text: 'Corvin sent a boy ahead with the reliquary. Reach Saint Veyr’s Abbey, on the crag to the north.', poi: 'abbey' },
  { on: 'talk:prior', title: 'Sanctuary', text: 'Speak with Prior Anselm before the abbey church.', poi: 'abbey' },
  { on: 'never', title: 'The Long Night', text: 'The boy lives. The reliquary is empty. Prior Anselm says that something walked out of it before it ever left Gravehaven.', reward: 120 },
];
export function questState(stage: number, map: WorldMap): QuestState {
  const q = EXPEDITION[Math.min(stage, EXPEDITION.length - 1)], p = q.poi ? map.pois.find((o) => o.id === q.poi) : undefined;
  return { stage, title: q.title, text: q.text, tx: p?.x, tz: p?.z };
}
