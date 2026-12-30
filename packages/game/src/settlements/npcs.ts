import type { WorldMap } from '../world/worldMap';
export interface NpcDef { id: string; name: string; x: number; z: number; yaw: number; look: number; shop?: string; lines: { day: string[]; night?: string[] }; /** Wander radius in metres. */ roam?: number; /** Goes indoors at dusk. */ indoors?: boolean; /** Recorded lines to use, when they belong to another person's id. */ voice?: string }

export function npcDefs(map: WorldMap): NpcDef[] {
  const a = map.terrain.abbey, HP = Math.PI / 2;
  const out: NpcDef[] = [
    { id: 'warden_captain', name: 'Captain Ysolde', x: 24.5, z: 9, yaw: -HP, look: 1, lines: { day: ['Corvin’s caravan is nine days late to Saint Veyr’s. Four wagons, eleven souls. The guild pays forty now, and more for the truth.', 'No one reaches the abbey in one day. Decide where you will stop before the light decides for you.'], night: ['The gate stays shut until dawn. If you are inside, be glad. If you hear knocking, it is not for you.'] } },
    { id: 'apothecary', name: 'Mother Tansy', x: -24.6, z: 11, yaw: HP, look: 2, shop: 'apothecary', lines: { day: ['Salt for what walks without feet. Rowan for what never needed them.'], night: ['I sell by candle too. Fear keeps no hours.'] } },
    { id: 'smith', name: 'Harrow the Smith', x: 26, z: -14.4, yaw: -HP, look: 3, shop: 'smith', lines: { day: ['Iron for wolves. For the other thing, see Tansy about silver.'], night: ['Forge stays lit. Folk sleep better hearing it.'] } },
    { id: 'innkeep', name: 'Bram of the Drowned Lantern', x: -25.4, z: -14.5, yaw: HP, look: 4, shop: 'innkeep', lines: { day: ['Bread, wood, oil. You will want three wood for a fire, and more to keep it till morning.'], night: ['Sit, then. Nothing out there improves in the dark.'] } },
    { id: 'guard_w', name: 'Gate Warden', x: -2.6, z: -110.5, yaw: Math.PI, look: 5, lines: { day: ['The gate shuts at nightfall and opens at dawn. We do not make exceptions. We tried it once.'], night: ['Shut is shut.'] } },
    { id: 'guard_e', name: 'Gate Warden', x: 2.6, z: -110.5, yaw: Math.PI, look: 6, lines: { day: ['If you hear the bell from the road, you are already too far.'], night: ['Step back from the bars.'] } },
    { id: 'priest', name: 'Canon Oswin', x: 3.8, z: 20.5, yaw: Math.PI, look: 7, lines: { day: ['The lamp in there has not gone out in four hundred years. I check it more often than I pray.'], night: ['Come in out of the dark.'] } },
    { id: 'prior', name: 'Prior Anselm', x: a.x + 1.5, z: a.z + 9.5, yaw: 0, look: 8, lines: { day: ['You walked it? Through the night? Then sit. The boy is alive. What he carried is another matter.', 'The reliquary was empty when he set it down. He swears it was heavy when he left.'] } },
    { id: 'monk', name: 'Sister Hale', x: a.x - 8, z: a.z + 15, yaw: 1, look: 9, roam: 5, shop: 'abbey', lines: { day: ['We ring the hour all night, so that anyone out there has something true to walk toward.'] } },
  ];
  const folk = [[-10, -8], [12, -14], [6, 10], [-14, 8], [-3, -40], [3, -72], [-2, -92], [16, 2], [-48, -3], [52, -3], [-12, -14], [9, 9], [-15, -5], [14, -9], [3, -30], [-3, -55], [2, -84], [-9, 16], [60, -3], [-66, -3], [12, 17], [-19, 14]] as const;
  const say = ['My cousin drives for Corvin.', 'Dusk comes earlier each week. No one says so.', 'I heard my own name from the wall last night.', 'Keep right of the monument. Luck.', 'You are going out there? By choice?', 'The birds stop first. Remember that.', 'They say the wood was here before the ground was.', 'Buy the bell. Trust me.', 'The tavern bars its door from the inside now.', 'My grandmother left rowan on the sill. I laughed at her.'];
  folk.forEach(([x, z], i) => out.push({ id: `folk${i}`, name: ['Townsman', 'Townswoman', 'Carter', 'Weaver', 'Lamplighter'][i % 5], x, z, yaw: i, look: 20 + i, roam: 7, indoors: i % 3 !== 0, voice: `folk${i % 10}`, lines: { day: [say[i % 10]] } }));
  return out;
}
