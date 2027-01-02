# todo 2026
## urgent
- fix orders gui
- what if regions cache which entities they contain?
- worldcomp_pathing.unregister throws when a behavior doesnt need a path, like sleep on ground
- make systems register the comp they want to be programmatically injected to map/world
- interactions: make a negative canfinish return put the interaction on hold, draining patience in the process
- plans: remove targets b and c and create a reservationtargets list
- - planner_build place plan fails because it's set to require a construction designation and when the first material 
	- is deposited on the designation, the designation gets removed and only the registered contruction block entity
	- remains. the designation is only used by the renderer to render ghost blocks where designations are
	- if a plan's behavior fails , and a new plan is returned by retrying the source planner, 
	- then the current interaction gets interrupted even though it's in a finishing state, by pathing behavior
	- of the new plan
	- implement failure reasons being returns along with behaviorresult.fail as strings
	- try to make behaviors and interactions fail without polling the fail conditions
- test door construction
- plans
- -maybe i dont need a taskstack for urgent plans if urgent plans cancel the previous plans
- -the queue on the other hand would be useful for player-forced enqueued plans
- optimize save/load
- extract drawable cell collections from rooms and zones and make roomrenderer and zonerenderer
- fix sword origin
- room wall cutouts
- ensure campfires work
- fix saplings texture
- automatically cut down plants and reposition items that are on stockpiles/construction designations/zones
- migrate stockpile and growing manager to static stockpilesystem
- fix bug when actor departs town
- player connection notifications
- speed indicators for other players
- "connecting to" before "awaiting response"
- extract chunk meshing from the chunk and into a separate renderer class
- remove positionqueries from lightingengine
- animations: maybe i need framegetter() in addition to weightgetter() for animations, 
- - so that instead of animations owning an interaction progress, have it the other way around?
## item preferences
- fix commiting only one role from TryGetPotentialNew(); for the item chosen to be picked up in PlannerInventory
## encounters
- make looting an encounter action instead of chaining from worldaction_attack
- consider actor relations during combat decisions
- make noncombat support an ally in need compete with looting a deafeted enemy by making personality (greediness) influence scores
## stats
- make interaction/animation speed influenced by a stat
## world actions
## effects
- effect flags: cancrit
- decide between GetStatModifiers() and StatMods[]
## world combat
- whenever an actor starts an attack world action on a target, based on the two actors's possibly stealth and perception skill respecitevly, either 
1. the target gets notified and can start attacking back immediately, or 
2. the target doesnt get notify and is essentially ambushed and only starts attacking back when the attacker's attack lands
- different base parry chances for different weapon families
## item preferences
- gui: decide how to display multiple roles per item instead of the first one found
- batch process items and item prefs delta event and packet dispatching
## overworld exploration and encounters
- separate explorationsystem that responds to actorexplorationevent?
## Future: Multi-specialist crafting pipeline
- Blacksmith crafts the base item using materials, techniques, and skill; these determine inherent stats and base quality.
- Specialized craftsmen (e.g. enchanters, jewelsmiths) can further enhance finished items.
- Each specialist's skill affects their contribution and potentially the item's final quality.
- Define how base-item quality and subsequent enhancements interact, including limits, replacement, and stacking.
- Preserve each enhancement's origin so final stats can be derived from construction and applied enhancements.
# todo 2025
## immediate
- maybe have crafting skill only affect durability?
- when building chunks, renderer.drawblock accepts the block as an arg, but drawcell requeries the chunk for block for no reason. i can cache them and pass them
- actors remember how much social need was satisfied from each other actor they have talked to, and it will influence their decision on who to talk to
- unknown block selection not revealing material in selection panel
- change entity materials from per-bone to a materialcomp, which defines whether the item has material at all, etc
- influence system for visitors to help with town tasks
- clarify auxiliary/additional targets to reserve in plans
- lean more into crafting commitments in crafting manager
- recipe / spell mastery / crafting order filter by actor
- move retrievefrominventory logic from smartequip to consumable planner
- front-back of shop cash registers/counters and workstations
- customer queues
- HUGE BUG: if smartequip has cause an actor to equip an item while his preexisting plan involved carrying another item, then the preexisting plan has to be aborted 
- - otherwise the actor will attempt to resume the plan with the wrong carried item
- head animation for conversations
- health going negative while losing it offmap
- make mood signed
- forsale flag: maybe keep forsale stockpiles that they simply automatically mark each item that lands within them as for sale?
- crafting: commit crafting contract not just before returning a final craft plan, but when the actor determines feasibility of a crafting order. to prevent other actors from trying to fulfil the same order inbeteen planner ticks
- crafting: figure out when to uncommit interrupted crafting commitments. maybe attach the craftingorder or the commitment to every plan returned by plannercrafting
- and let craftingmanager listen to actorassigneplan events, and uncommit whenever a plan doesnt have the commited order attached
- offmapactivity meet other npc and gain social need
- dev/debug increase/decrease skill levels
- recalculate path on cell invalidation
- buffs + buff/blessing town service
- restaurant town service
- bank town service (adventurers deposit their leftover coins before going out for adventure)
- make conversation requests expire (currently by patience)
- 
- create primary raw material processing workstations
- separate pathing behavior from interaction behavior. probably dont need behaviorexecuteplan anymore, just assume that all behaviors are a path to an interaction
- repair: create a blockrepaircomp for workstations with repair capability that holds repair charges similar to how 
blockfuelcomp holds fuel, and make it rechargable by scraps, which are byproducts from raw material refinement
(logs => planks + wood scraps, ore => ingots + metal scraps, etc)
- plans: maybe rename targeta and targetb to interactiontarget and pathingtarget, and accept a list of extra targets to reserve optionally
- sending empty snapshots: if i send empty snapshots, then entities "jump" to their next position on the client. if i dont send empty snapshots, entities "jump" to the position they last rested at when they start moving again on clients
- durability-repair
- harvesting-cooking
- list<control> controls make it private
- change camera.rotation to int instead of double
- influence resource for having visitors help with town jobs? or only when a certain reputation thershold has been reached?
- change camera zoom to only be >=1 , and for <1 make it actually reduce the rendertarget bounds (for 1-1 pixel mapping)
- change regionnodes to be the actual cell the actors stand in, instead of the cell below (WHAT WAS I THINKING)
- cleanup interactions/blocks
- construction designations: instead of drawing on the chunk's meshes, let construction manager have its own mesh. this way it will only serve as a layer/interface to select cells, intead of actually placing dummy "designation" blocks
- lumberjacking: two distinct designations: 1)chop down explicitly: forces actors to clear trees immediately, 2)chop down only when wood stocks lower than min set limit
- crafting: clear workstation surface from irrelevant items before working
- make maps, slots, and containers, implement iowner with an add and remove method, adding to a container, removes it from the last one
  - not 100% necessary if i do entity.map?.despawn(entity), entity.slot?.set(null), entity.container?.remove(entity) at each entry point
- fix moodlets being checked only in specific context (dont check the noroom moodlet for non town members)
  - [Open MoodletDef.cs](Components/Mood/MoodletDef.cs)
- fix "visitor" visiting for the first time when not actually the first time 
- use getbuffer() instead of toarray() for outgoing packet streams [Open Stream.cs](Network/Stream.cs)
- order town memebers to transfer an inventory item to another member
  - this item is marked for transfer and in the first opportunity a relevant taskgiver will push this task to the owner which will then path to the target actor and perform the interaction
  - or (easier way maybe) the item can be assigned an owner through its ui, which is also accessible by clicking on it within an actor inventory, and the its owner can be set there.
	- the mentioned task giver periodically scans the actor inventory for items that have a different owner, and creates task to maybe to give it to them, or move it to a stockpile
  - instead of single actor ownership / or on top of, maybe create "shared" items, and toggle which ai actors are permitted to use it
## networking
## gui
- xml driven
## ai
### town members
- create a item like/dislike registry . use it to add a temporary dislike for items that are dropped from the inventory as a result of player input, to prevent the actor from immediately picking it up back again
## content
### npc visitors (players)
- npcs can die and lose their equipment
  - the lost equipment still exists in the world, maybe the enemy that killed them steals it
  - lost equipment are added to a pool that other adventurers have a chance to come across
- npc equipment loses durability, when they break they come back to town to buy new
- npc chance to visit the town increases as:
  - their equipment loses durability or breaks, so they need to repair or buy new
  - their inventory fills up so they need to come back to sell
- visitor will help with town tasks if they like the town enough
  - or you can create quests that reward visitors from helping with things like digging and chopping?
  #### quests
  - make a quest posting board object that the visitor will go accept quests from. when a player creates a quest, in order for it to be available to visitors, the quest reward budget has to be commited. for example if the player creates a quest (bring bag 10 rat tailes: reward 1 gold) then the player has the option to commit some budget to it, for example, 100 gold. then the quest can be available to visitor as long as the budget hsan't been fully comsumed by successful quest returns
### off-map npc exploration
- create enemy entities. entities in general shouldn't necessarily have a graphics componentnecessarily, or a sprite/animation associated with it, because they can also simply live off-map to act as npc encounters