# StandGuard VR - User Interactions Flowchart

This flowchart documents all user interaction paths from Section 5.4+ of the Game Design Document.

## Complete Scenario Flow

```mermaid
flowchart TD
    START([Scenario Begins<br>5:00 on countdown]) --> SCAN

    subgraph SCAN["5.4.1 Scanning Feedback (4:45)"]
        SC1[Narrator guides environmental scan]
        SC1 --> SC2{Player looks at<br>environment elements}
        SC2 --> SC3[Bench: sit or duck behind]
        SC2 --> SC4[Parked cars: cover, exit route]
        SC2 --> SC5[Streetlight: stay in light]
        SC2 --> SC6[Hedge: limits movement]
        SC2 --> SC7[Darkness: avoid]
        SC3 & SC4 & SC5 & SC6 & SC7 --> SC8[Elements glow + floating labels]
    end

    SCAN --> PED

    subgraph PED["5.4.2 Pedestrian Dodge (4:30)"]
        PD1[Pedestrian NPC approaches]
        PD1 --> PD2{Player behavior?}
        PD2 -->|Sidesteps| PD3["Pass without incident<br>✓ Positive feedback"]
        PD2 -->|Alert but<br>stationary| PD4["NPC stops within 1 foot<br>Pauses 1 second"]
        PD4 --> PD4a["⚠ Warning: maintain space"]
        PD2 -->|Not alert| PD5["Close approach + pause"]
        PD5 --> PD5a["⚠ Warning: no reaction time"]
    end

    PED --> PHASE1

    subgraph PHASE1["Phase 1: Social Violence - Racial Harassment (3:30-3:00)"]
        direction TB
        P1_1[Homeless NPC arrives<br>Erratic behavior, arguing with hallucination]
        P1_1 --> P1_2[NPC targets old lady<br>with racial harassment]
        P1_2 --> P1_3{Player intervention<br>choice}

        P1_3 -->|Path A<br>Distract| P1_A["Approach old lady with pretext<br>'Is this the stop for the 242?'"]
        P1_A --> P1_A2["NPC attention redirects<br>Situation de-escalates"]
        P1_A2 --> P1_OK["✓ Recommended for<br>social violence"]

        P1_3 -->|Path B<br>Delegate| P1_B["Call 911 or 988<br>Crisis Lifeline"]
        P1_B --> P1_B2["Help dispatched<br>Takes time to arrive"]

        P1_3 -->|Path C<br>Document| P1_C["Observe from distance<br>Phone camera recording"]
        P1_C --> P1_C2["Passive but acceptable<br>Victim experiences full harassment"]

        P1_3 -->|Path D<br>Direct| P1_D["Confront homeless NPC<br>Tell-phase commands"]
        P1_D --> P1_D2{Player language?}
        P1_D2 -->|Aggressive| P1_D3["NPC ESCALATES<br>Louder, more agitated"]
        P1_D3 --> P1_D4["⚠ Instructional pause:<br>Confrontation escalates crisis"]
        P1_D2 -->|Calm| P1_D5[May redirect attention]

        P1_3 -->|Path E<br>Inaction| P1_E["Player does nothing"]
        P1_E --> P1_E2["Harassment continues<br>Victim feels abandoned"]
    end

    PHASE1 --> FIVDONTS

    subgraph FIVDONTS["Phase 1: Five Don'ts Check"]
        FD1{Player violated<br>Five Don'ts?}
        FD1 -->|Insult| FD2["Immediate escalation"]
        FD1 -->|Challenge| FD3["Invites confrontation"]
        FD1 -->|Threaten| FD4["Fight-or-flight trigger"]
        FD1 -->|Block exit| FD5["Re-escalation"]
        FD1 -->|Fear commands| FD6["Transparent, provocative"]
        FD1 -->|None| FD7[Continue to resolution]
    end

    FIVDONTS --> FACESAVE

    subgraph FACESAVE["Face-Saving Exit Window (10 seconds)"]
        FS1[NPC begins disengaging<br>Backing away, breaking eye contact]
        FS1 --> FS2{Player action<br>during window?}
        FS2 -->|Tell-phase<br>command| FS3["RE-ESCALATION<br>NPC turns back, louder"]
        FS2 -->|Move toward<br>NPC| FS3
        FS2 -->|Fence<br>position| FS3
        FS2 -->|Allow<br>exit| FS4["NPC leaves<br>Phase 1 resolved"]
        FS3 --> FS5["⚠ 'When someone is leaving,<br>let them leave'"]
    end

    FACESAVE --> PHASE2

    subgraph PHASE2["Phase 2: Predatory Violence (2:15)"]
        direction TB
        P2_1[Criminal NPC enters<br>Slow, quiet, controlled, observant]
        P2_1 --> P2_2[Criminal observes vulnerable target<br>Old lady shaken from Phase 1]
        P2_2 --> P2_MANIP[Manipulation signals]

        P2_MANIP --> P2_M1["Forced teaming: 'That was terrible, right?'"]
        P2_MANIP --> P2_M2["Loan sharking: 'Let me help you'"]
        P2_MANIP --> P2_M3["Ignoring 'no': persists despite discomfort"]

        P2_M1 & P2_M2 & P2_M3 --> P2_3{Player intervention<br>choice}

        P2_3 -->|Path A<br>Direct| P2_A["Tell-phase commands<br>Fence position<br>Visible presence"]
        P2_A --> P2_OK["✓ Recommended for<br>predatory violence"]

        P2_3 -->|Path B<br>Delegate| P2_B["Call 911<br>Bus driver at 0:00"]
        P2_B --> P2_B2["Valid but insufficient alone<br>Help takes time"]

        P2_3 -->|Path C<br>Document| P2_C["Photo, description<br>Note direction of flight"]
        P2_C --> P2_C2["Supplement only<br>Does not protect victim"]

        P2_3 -->|Path D<br>Distract| P2_D["Indirect distraction"]
        P2_D --> P2_D2["INEFFECTIVE<br>Criminal waits it out"]

        P2_3 -->|Path E<br>Delay| P2_E["Wait and observe"]
        P2_E --> P2_E2["DANGEROUS<br>Victim bears full cost"]
    end

    P2_OK --> BOUNDARY

    subgraph BOUNDARY["Boundary Testing Sequence"]
        BT1["Criminal tests player boundaries"]
        BT1 --> BT2["Verbal probe:<br>'I'm just trying to help. Relax.'"]
        BT2 --> BT3{Player response?}
        BT3 -->|Backs down| BT4[Criminal notes weakness]
        BT3 -->|Maintains| BT5["Distance probe:<br>Half-step toward player"]
        BT5 --> BT6{Player response?}
        BT6 -->|Flinches/<br>steps back| BT4
        BT6 -->|Maintains<br>fence| BT7["Intent reveal:<br>Eyes flick to purse"]
        BT7 --> BT8{Player recognizes<br>Rule of Three?}
        BT8 -->|Yes, escalates<br>response| BT9["Criminal DISENGAGES<br>Cost too high"]
        BT8 -->|No| BT4
        BT4 --> THEFT
    end

    subgraph THEFT["Purse Theft Resolution"]
        TH1[Criminal shoves old lady]
        TH1 --> TH2[Old lady falls beside bench<br>Criminal grabs purse and flees]
        TH2 --> TH3{Player decision}
        TH3 -->|Step toward<br>criminal| TH4["CHASE intent<br>(not depicted)"]
        TH3 -->|Stay with<br>victim| TH5[STAY with old lady]
    end

    P2_D2 & P2_E2 --> THEFT
    BT9 --> POST
    TH4 & TH5 --> POST

    subgraph POST["Post-Incident (0:30)"]
        PI1["'Threat gone. Scan — anyone else?'"]
        PI1 --> PI2[Player scans for secondary threats]
        PI2 --> PI3[Victim Support Sequence]
        PI3 --> VS1["1. Check injuries:<br>'Are you hurt?'"]
        VS1 --> VS2["2. Reassure:<br>'You're safe now'"]
        VS2 --> VS3["3. Validate harassment:<br>'What happened was wrong'"]
        VS3 --> VS4["4. Offer help:<br>'Can I call someone?'"]
        VS4 --> VS5["5. Offer accountability:<br>'I can be a witness'"]
        VS5 --> VS6["6. Stay until bus arrives (0:00)"]
    end

    POST --> ENDSCENE([Bus arrives<br>Scene ends])
```

## Cooper Color Code States (Reference)

The player's awareness state affects criminal AI behavior:

```mermaid
flowchart LR
    subgraph COOPER["Player Awareness States"]
        W[White<br>Unaware] --> Y[Yellow<br>Scanning]
        Y --> O[Orange<br>Focused on NPC]
        O --> R[Red<br>Fence + Focus]
        R --> B[Black<br>Combat/Freeze]
    end

    subgraph DETECTION["How Criminal Detects State"]
        D1["3+ directions looked<br>in 10 seconds"] --> Y
        D2["3+ seconds focus<br>on single NPC"] --> O
        D3["Fence position +<br>sustained focus"] --> R
    end
```

## Intervention Strategy Summary

```mermaid
flowchart TD
    subgraph SOCIAL["Social/Crisis Violence"]
        S1["✓ Distract - redirect attention"]
        S2["✓ Delegate - call 988/911"]
        S3["⚠ Document - passive"]
        S4["✗ Direct confront - escalates"]
    end

    subgraph PREDATORY["Predatory Violence"]
        P1["✓ Direct - change cost/benefit"]
        P2["⚠ Delegate - too slow alone"]
        P3["⚠ Document - supplement only"]
        P4["✗ Distract - ineffective"]
        P5["✗ Delay - dangerous"]
    end
```
