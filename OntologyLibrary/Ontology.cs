using System;
using System.Collections.Generic;
using System.Linq;

namespace ConceptReasoningSystem
{
    public class Frame
    {
        public string Name { get; }
        public Dictionary<string, Type> Slots { get; }

        public Frame(string name)
        {
            Name = name;
            Slots = new Dictionary<string, Type>();
        }

        public void AddSlot(string slotName, Type slotType)
        {
            Slots[slotName] = slotType;
        }

        public override string ToString() => $"Frame({Name})";
    }
    
    
    public class Concept
    {
        public string Name { get; }
        public List<Concept> Parents { get; }
        public Frame AssociatedFrame { get; set; }

        public Concept(string name, Frame frame = null)
        {
            Name = name;
            Parents = new List<Concept>();
            AssociatedFrame = frame;
        }

        public void AddParent(Concept parent)
        {
            if (!Parents.Contains(parent))
                Parents.Add(parent);
        }

        // Transitive check of ISA (this is subConcept of other)
        private bool IsSubConceptOfRecursive(Concept other, HashSet<Concept> visited)
        {
            if (this == other) return true;
            if (visited.Contains(this)) return false;
            visited.Add(this);
            foreach (var parent in Parents)
            {
                if (parent.IsSubConceptOfRecursive(other, visited))
                    return true;
            }
            return false;
        }

        public bool IsSubConceptOf(Concept other)
        {
            if (other == null) return false;
            return IsSubConceptOfRecursive(other, new HashSet<Concept>());
        }

        public override string ToString() => $"Concept({Name})";
    }

    
    public class ConceptInstance
    {
        public string Name { get; }
        public Concept Type { get; }
        public Dictionary<string, object> SlotValues { get; }

        public ConceptInstance(string name, Concept type)
        {
            Name = name;
            Type = type;
            SlotValues = new Dictionary<string, object>();
        }

        public void SetSlotValue(string slotName, object value)
        {
            SlotValues[slotName] = value;
        }

        // instance-of check with transitive ISA
        public bool IsInstanceOf(Concept concept)
        {
            return Type.IsSubConceptOf(concept);
        }

        public override string ToString() => $"{Name} : {Type.Name}";
    }

    // ---------- ADT: Relation (with ISA among relations) ----------
    public class Relation
    {
        public string Name { get; }
        public Concept Domain { get; }
        public Concept Range { get; }
        public List<Relation> Parents { get; }

        public Relation(string name, Concept domain, Concept range)
        {
            Name = name;
            Domain = domain;
            Range = range;
            Parents = new List<Relation>();
        }

        public void AddParent(Relation parent)
        {
            if (!Parents.Contains(parent))
                Parents.Add(parent);
        }

        private bool IsSubRelationOfRecursive(Relation other, HashSet<Relation> visited)
        {
            if (this == other) return true;
            if (visited.Contains(this)) return false;
            visited.Add(this);
            foreach (var parent in Parents)
            {
                if (parent.IsSubRelationOfRecursive(other, visited))
                    return true;
            }
            return false;
        }

        public bool IsSubRelationOf(Relation other)
        {
            if (other == null) return false;
            return IsSubRelationOfRecursive(other, new HashSet<Relation>());
        }

        public override string ToString() => $"Relation({Name})";
    }

    // ---------- ADT: RelationInstance ----------
    public class RelationInstance
    {
        public string Name { get; }
        public Relation Type { get; }
        public ConceptInstance Left { get; }
        public ConceptInstance Right { get; }

        public RelationInstance(string name, Relation type, ConceptInstance left, ConceptInstance right)
        {
            Name = name;
            Type = type;
            Left = left;
            Right = right;
        }

        // instance-of check for relations (with transitive ISA on relations)
        public bool IsInstanceOf(Relation relation)
        {
            return Type.IsSubRelationOf(relation);
        }

        public override string ToString() => $"{Name} : {Left.Name} --{Type.Name}--> {Right.Name}";
    }

    // ---------- ADT: PossibleWorld ----------
    public class PossibleWorld
    {
        public string Id { get; }
        public List<ConceptInstance> Instances { get; }
        public List<RelationInstance> RelationInstances { get; }

        public PossibleWorld(string id)
        {
            Id = id;
            Instances = new List<ConceptInstance>();
            RelationInstances = new List<RelationInstance>();
        }

        public void AddInstance(ConceptInstance instance) => Instances.Add(instance);
        public void AddRelationInstance(RelationInstance relInstance) => RelationInstances.Add(relInstance);

        public override string ToString() => $"World({Id})";
    }

    // ---------- ADT: KripkeScale (simplified) ----------
    public class KripkeScale
    {
        public List<PossibleWorld> Worlds { get; }
        private Dictionary<PossibleWorld, List<PossibleWorld>> _accessibility;

        public KripkeScale()
        {
            Worlds = new List<PossibleWorld>();
            _accessibility = new Dictionary<PossibleWorld, List<PossibleWorld>>();
        }

        public void AddWorld(PossibleWorld world)
        {
            if (!Worlds.Contains(world))
            {
                Worlds.Add(world);
                _accessibility[world] = new List<PossibleWorld>();
            }
        }

        public void SetAccessible(PossibleWorld from, PossibleWorld to)
        {
            if (!Worlds.Contains(from) || !Worlds.Contains(to))
                throw new ArgumentException("Worlds must be part of the scale");
            if (!_accessibility[from].Contains(to))
                _accessibility[from].Add(to);
        }

        public IReadOnlyList<PossibleWorld> GetAccessibleWorlds(PossibleWorld from)
        {
            return _accessibility.ContainsKey(from) ? _accessibility[from].AsReadOnly() : new List<PossibleWorld>().AsReadOnly();
        }
    }

    
}