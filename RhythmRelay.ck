OscOut xmit;
xmit.dest("127.0.0.1", 12000);

OscRecv recv;
12001 => recv.port;
recv.listen();

recv.event("/play") @=> OscEvent playEvent;
recv.event("/newbar,iiii") @=> OscEvent barEvent;
recv.event("/reset") @=> OscEvent resetEvent;
recv.event("/countin") @=> OscEvent countEvent;
recv.event("/gameover") @=> OscEvent gameOverEvent;

// SETTINGS

4 => int BAR_SIZE;

300::ms => dur STEP_TIME;

int sequence[0];

// SOUNDS

fun void playNote()
{
    SawOsc osc => LPF filt => ADSR env => dac;

    1800 => filt.freq;
    Math.random2(300,700) => osc.freq;

    env.set(10::ms, 20::ms, .4,40::ms);

    env.keyOn();
    70::ms => now;

    env.keyOff();
    70::ms => now;

    osc =< dac;
}

fun void click()
{
    Impulse imp => LPF filt => Gain g => dac;

    6000 => filt.freq;
    3.0 => g.gain;

    1 => imp.next;

    75::ms => now;

    g =< dac;
}

fun void countIn()
{
    for(0 => int i; i < 4; i++)
    {
        click();
        STEP_TIME => now;
    }
}

fun void gameOverSound()
{
    SinOsc s => ADSR env => dac;

    env.set(10::ms, 50::ms, .4, 100::ms);

    env.keyOn();

    800 => s.freq;
    150::ms => now;

    500 => s.freq;
    150::ms => now;

    250 => s.freq;
    300::ms => now;

    env.keyOff();
    200::ms => now;

    s =< dac;
}

// SEQUENCE GENERATION

fun void generateChuckBar()
{
    0 => int noteCount;

    for(0 => int i; i < BAR_SIZE; i++)
    {
        if(Math.random2(0,100) < 50)
        {
            sequence << 1;
            noteCount++;
        }
        else
        {
            sequence << 0;
        }
    }

    if(noteCount == 0)
    {
        1 => sequence[sequence.size()-BAR_SIZE+ Math.random2(0,BAR_SIZE-1)];
    }
}

// SEND TO PROCESSING

fun void sendSequence()
{
    xmit.start("/sequence");

    for(0 => int i; i < sequence.size(); i++)
    {
        sequence[i] => xmit.add;
    }
    xmit.send();
}

// PLAY SEQUENCE

fun void playSequence()
{
    <<< "playing sequence..." >>>;

    for(0 => int i; i < sequence.size(); i++)
    {
        if(sequence[i] == 1)
        {
            spork ~ playNote();
        }

        STEP_TIME => now;
    }
}

// OSC LISTENERS

fun void listenForPlay()
{
    while(true)
    {
        playEvent => now;

        while(playEvent.nextMsg())
        {
            // count-in before listening
            countIn();

            playSequence();

            sendSequence();
        }
    }
}

fun void listenForCountIn()
{
    while(true)
    {
        countEvent => now;

        while(countEvent.nextMsg())
        {
            countIn();
        }
    }
}

fun void listenForBars()
{
    while(true)
    {
        barEvent => now;

        while(barEvent.nextMsg())
        {
            <<< "received player bar" >>>;

            for(0 => int i; i < BAR_SIZE; i++)
            {
                barEvent.getInt()
                    => int value;

                sequence << value;
            }

            generateChuckBar();

            <<< "new sequence length:",
                sequence.size() >>>;
        }
    }
}

fun void listenForReset()
{
    while(true)
    {
        resetEvent => now;

        while(resetEvent.nextMsg())
        {
            sequence.clear();

            generateChuckBar();

            <<< "game reset" >>>;
        }
    }
}

fun void listenForGameOver()
{
    while(true)
    {
        gameOverEvent => now;

        while(gameOverEvent.nextMsg())
        {
            spork ~ gameOverSound();
        }
    }
}

// STARTUP

generateChuckBar();

spork ~ listenForPlay();
spork ~ listenForBars();
spork ~ listenForReset();
spork ~ listenForCountIn();
spork ~ listenForGameOver();

<<< "Rhythm Relay running..." >>>;

while(true)
{
    1::second => now;
}